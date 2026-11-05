using System.Threading.RateLimiting;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.RateLimiting;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Tests.RateLimiting;

public class SlidingWindowRateLimitingTests
{
    [Theory]
    [InlineData(1, "00:00:00.001", 1, true)]
    [InlineData(10_000, "01:00:00", 100, true)]
    [InlineData(0, "00:01:00", 5, false)]
    [InlineData(10_001, "00:01:00", 5, false)]
    [InlineData(10, "00:00:00", 5, false)]
    [InlineData(10, "-00:00:01", 5, false)]
    [InlineData(10, "00:01:00", 0, false)]
    [InlineData(10, "00:01:00", 101, false)]
    public void IsValid_ShouldAcceptOnlyLimitsWithinTheRanges(
        int permitLimit,
        string window,
        int segmentsPerWindow,
        bool expected)
    {
        var limit = new SlidingWindowLimit
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.Parse(window),
            SegmentsPerWindow = segmentsPerWindow
        };

        limit.IsValid().Should().Be(expected);
    }

    [Fact]
    public void SegmentLength_ShouldBeTheWindowDividedIntoItsSegments()
    {
        var limit = new SlidingWindowLimit { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 6 };

        limit.SegmentLength.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void CreatePartition_ShouldRejectRequestsOverTheLimitAtOnce()
    {
        var limit = new SlidingWindowLimit { PermitLimit = 2, Window = TimeSpan.FromHours(1), SegmentsPerWindow = 1 };
        var partition = SlidingWindowRateLimiting.CreatePartition("client", limit);
        using var limiter = partition.Factory(partition.PartitionKey);

        var leases = Enumerable.Range(0, 3).Select(_ => limiter.AttemptAcquire()).ToArray();

        partition.PartitionKey.Should().Be("client");
        leases.Select(lease => lease.IsAcquired).Should().Equal(true, true, false);
        limiter.GetStatistics()!.CurrentQueuedCount.Should().Be(0);
    }

    [Fact]
    public void SetRetryAfter_ShouldPreferTheWaitTheLeaseReports()
    {
        var context = Rejection(TimeSpan.FromSeconds(30));

        SlidingWindowRateLimiting.SetRetryAfter(context, TimeSpan.FromSeconds(10));

        context.HttpContext.Response.Headers.RetryAfter.ToString().Should().Be("30");
    }

    [Theory]
    [InlineData("00:00:10", "10")]
    [InlineData("00:00:02.100", "3")]
    [InlineData("00:00:00.200", "1")]
    public void SetRetryAfter_ShouldRoundTheFallbackUpToWholeSeconds_WhenTheLeaseReportsNone(
        string fallback,
        string expected)
    {
        var context = Rejection(retryAfter: null);

        SlidingWindowRateLimiting.SetRetryAfter(context, TimeSpan.Parse(fallback));

        context.HttpContext.Response.Headers.RetryAfter.ToString().Should().Be(expected);
    }

    [Fact]
    public void SetRetryAfter_ShouldLeaveTheHeaderOut_WhenNoWaitIsKnown()
    {
        var context = Rejection(retryAfter: null);

        SlidingWindowRateLimiting.SetRetryAfter(context, fallback: null);

        context.HttpContext.Response.Headers.ContainsKey("Retry-After").Should().BeFalse();
    }

    [Fact]
    public async Task WriteRejectionAsync_ShouldWriteTheRetryAfterAndTheCodedProblem()
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = Rejection(retryAfter: null);
        context.HttpContext.RequestServices = services;
        context.HttpContext.Request.Path = "/connect/token";
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests; // set by the rate limiter before OnRejected
        context.HttpContext.Response.Body = new MemoryStream();
        var error = new Error("Sample.TooManyRequests", "Too many requests, try again later.");

        await SlidingWindowRateLimiting.WriteRejectionAsync(context, error, TimeSpan.FromSeconds(10));

        var response = context.HttpContext.Response;
        response.StatusCode.Should().Be(StatusCodes.Status429TooManyRequests);
        response.Headers.RetryAfter.ToString().Should().Be("10");
        response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(response.Body);
        var root = body.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(StatusCodes.Status429TooManyRequests);
        root.GetProperty("title").GetString().Should().Be("Too Many Requests");
        root.GetProperty("detail").GetString().Should().Be(error.Message);
        root.GetProperty("instance").GetString().Should().Be("/connect/token");
        root.GetProperty("code").GetString().Should().Be(error.Code);
    }

    private static OnRejectedContext Rejection(TimeSpan? retryAfter) => new()
    {
        HttpContext = new DefaultHttpContext(),
        Lease = new RejectedLease(retryAfter)
    };

    private sealed class RejectedLease(TimeSpan? retryAfter) : RateLimitLease
    {
        public override bool IsAcquired => false;

        public override IEnumerable<string> MetadataNames =>
            retryAfter is null ? [] : [MetadataName.RetryAfter.Name];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = retryAfter;
            return retryAfter is not null && metadataName == MetadataName.RetryAfter.Name;
        }
    }
}
