using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Sporeo.Identity.Api.Configuration;
using Errors = Sporeo.Identity.Core.Common.Errors;

namespace Sporeo.Identity.Api.RateLimiting;

/// <summary>
/// Per-client rate limiting of the endpoints that accept requests without an access token, and of the account
/// deletion, which checks a password. The limiter runs before authentication, so every policy partitions by address.
/// </summary>
internal static class IdentityRateLimiting
{
    public const string TokenPolicy = "identity-token";
    public const string RegisterPolicy = "identity-register";
    public const string ForgotPasswordPolicy = "identity-forgot-password";
    public const string ResetPasswordPolicy = "identity-reset-password";
    public const string DeleteAccountPolicy = "identity-delete-account";
    public const string ConfirmEmailPolicy = "identity-confirm-email";
    public const string ResendConfirmationPolicy = "identity-resend-confirmation";

    private const string TokenPath = "/connect/token";

    public static IServiceCollection AddIdentityRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<IdentityRateLimitOptions>()
            .Bind(configuration.GetSection(IdentityRateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => IsValid(options.Password) && IsValid(options.Refresh) && IsValid(options.Register) &&
                           IsValid(options.ForgotPassword) && IsValid(options.ResetPassword) &&
                           IsValid(options.DeleteAccount) && IsValid(options.ConfirmEmail) &&
                           IsValid(options.ResendConfirmation),
                "Identity:RateLimiting limits require a PermitLimit of 1-10000, a positive Window and 1-100 SegmentsPerWindow.")
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(TokenPolicy, CreateTokenPartition);
            limiter.AddPolicy(RegisterPolicy, CreateRegisterPartition);
            limiter.AddPolicy(ForgotPasswordPolicy, CreateForgotPasswordPartition);
            limiter.AddPolicy(ResetPasswordPolicy, CreateResetPasswordPartition);
            limiter.AddPolicy(DeleteAccountPolicy, CreateDeleteAccountPartition);
            limiter.AddPolicy(ConfirmEmailPolicy, CreateConfirmEmailPartition);
            limiter.AddPolicy(ResendConfirmationPolicy, CreateResendConfirmationPartition);
            limiter.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    /// <summary>
    /// Adds the rate limiter. Token requests are limited by their grant type, which sits in the form body, so the form
    /// of a token request is read first; the limiter can only read it synchronously, and only once it is buffered.
    /// OpenIddict reads the same cached form later, so the body is still read once.
    /// </summary>
    public static WebApplication UseIdentityRateLimiter(this WebApplication app)
    {
        app.UseWhen(IsTokenFormRequest, branch => branch.Use(async (context, next) =>
        {
            try
            {
                await context.Request.ReadFormAsync(context.RequestAborted);
            }
            catch (Exception exception) when (exception is InvalidDataException or BadHttpRequestException)
            {
                // A malformed form is rejected by OpenIddict with invalid_request; the limiter treats it as a sign-in.
            }

            await next(context);
        }));

        app.UseRateLimiter();

        return app;
    }

    private static bool IsTokenFormRequest(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method) &&
        context.Request.Path.Equals(TokenPath, StringComparison.OrdinalIgnoreCase) &&
        context.Request.HasFormContentType;

    private static RateLimitPartition<string> CreateTokenPartition(HttpContext context)
    {
        var (kind, limit) = SelectTokenLimit(context);

        return CreateClientPartition(context, kind, limit);
    }

    private static RateLimitPartition<string> CreateRegisterPartition(HttpContext context) =>
        CreateClientPartition(context, "register", GetOptions(context).Register);

    private static RateLimitPartition<string> CreateForgotPasswordPartition(HttpContext context) =>
        CreateClientPartition(context, "forgot-password", GetOptions(context).ForgotPassword);

    private static RateLimitPartition<string> CreateResetPasswordPartition(HttpContext context) =>
        CreateClientPartition(context, "reset-password", GetOptions(context).ResetPassword);

    private static RateLimitPartition<string> CreateDeleteAccountPartition(HttpContext context) =>
        CreateClientPartition(context, "delete-account", GetOptions(context).DeleteAccount);

    private static RateLimitPartition<string> CreateConfirmEmailPartition(HttpContext context) =>
        CreateClientPartition(context, "confirm-email", GetOptions(context).ConfirmEmail);

    private static RateLimitPartition<string> CreateResendConfirmationPartition(HttpContext context) =>
        CreateClientPartition(context, "resend-confirmation", GetOptions(context).ResendConfirmation);

    // Behind the gateway RemoteIpAddress is the client address that UseForwardedHeaders takes from the trusted proxies
    // (ForwardedHeaders section); a request that comes straight from a client keeps its own address.
    private static RateLimitPartition<string> CreateClientPartition(
        HttpContext context,
        string kind,
        SlidingWindowLimit limit)
    {
        var clientKey = $"{kind}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetSlidingWindowLimiter(clientKey, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = limit.PermitLimit,
            Window = limit.Window,
            SegmentsPerWindow = limit.SegmentsPerWindow,
            QueueLimit = 0
        });
    }

    private static IdentityRateLimitOptions GetOptions(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<IdentityRateLimitOptions>>().Value;

    // Refreshes get their own, higher limit. Everything else, including a request whose form could not be read,
    // counts as a sign-in, so a broken body never escapes the stricter limit.
    private static (string Kind, SlidingWindowLimit Limit) SelectTokenLimit(HttpContext context)
    {
        var options = GetOptions(context);

        // Only the form buffered by UseIdentityRateLimiter is read: Request.Form would read the body synchronously.
        var grantType = context.Features.Get<IFormFeature>()?.Form?[OpenIddictConstants.Parameters.GrantType].ToString();

        return grantType == OpenIddictConstants.GrantTypes.RefreshToken
            ? ("refresh", options.Refresh)
            : ("password", options.Password);
    }

    // A rate limit is not an OAuth error, so the token endpoint answers it with ProblemDetails like every other endpoint.
    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ||
            TryGetSegmentLength(httpContext, out retryAfter))
        {
            httpContext.Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = Errors.RateLimiting.TooManyRequests.Message,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["code"] = Errors.RateLimiting.TooManyRequests.Code;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }

    // The sliding window limiter reports no retry-after; the oldest segment, and its permits, expire one segment later.
    private static bool TryGetSegmentLength(HttpContext httpContext, out TimeSpan segmentLength)
    {
        var policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        SlidingWindowLimit? limit = policyName switch
        {
            TokenPolicy => SelectTokenLimit(httpContext).Limit,
            RegisterPolicy => GetOptions(httpContext).Register,
            ForgotPasswordPolicy => GetOptions(httpContext).ForgotPassword,
            ResetPasswordPolicy => GetOptions(httpContext).ResetPassword,
            DeleteAccountPolicy => GetOptions(httpContext).DeleteAccount,
            ConfirmEmailPolicy => GetOptions(httpContext).ConfirmEmail,
            ResendConfirmationPolicy => GetOptions(httpContext).ResendConfirmation,
            _ => null
        };

        segmentLength = limit is null ? TimeSpan.Zero : limit.Window / limit.SegmentsPerWindow;
        return limit is not null;
    }

    private static bool IsValid(SlidingWindowLimit? limit) =>
        limit is { PermitLimit: >= 1 and <= 10_000, SegmentsPerWindow: >= 1 and <= 100 } &&
        limit.Window > TimeSpan.Zero;
}
