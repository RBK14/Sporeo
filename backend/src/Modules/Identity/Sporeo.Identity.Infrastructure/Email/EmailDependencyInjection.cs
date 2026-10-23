using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Email;

/// <summary>
/// Registers the e-mail delivery: <see cref="IEmailSender"/> over SMTP and the <see cref="FrontendLinks"/> that the
/// e-mails carry. Kept apart from the token server, so a host that only sends e-mails, such as the administrator CLI,
/// does not build it; <c>--migrate</c> sends none and does not register it.
/// </summary>
public static class EmailDependencyInjection
{
    /// <summary>
    /// Adds <see cref="IEmailSender"/> and <see cref="FrontendLinks"/> with their validated options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>Email:Smtp</c> and <c>Identity:Frontend</c> sections.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEmail(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>());

        services.AddOptions<FrontendLinkOptions>()
            .Bind(configuration.GetSection(FrontendLinkOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<FrontendLinkOptions>, FrontendLinkOptionsValidator>());

        services.TryAddSingleton(provider =>
        {
            var links = provider.GetRequiredService<IOptions<FrontendLinkOptions>>().Value;
            return new FrontendLinks(links.BaseUrl!, links.ResetPasswordPath, links.ConfirmEmailPath);
        });

        services.TryAddSingleton<ISmtpClientFactory, SmtpClientFactory>();
        services.TryAddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
