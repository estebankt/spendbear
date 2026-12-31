using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using SpendBear.SharedKernel;
using StatementImport.Api.Controllers;

namespace SpendBear.Api;

/// <summary>
/// Limits per signed-in user. Requests without a valid token aren't counted: they all arrive through
/// the frontend's servers, so they can't be told apart, and they end in a cheap 401.
/// </summary>
public static class RateLimiting
{
    public static IServiceCollection AddUserRateLimits(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new Error("RateLimit.Exceeded", "You've done this too many times in a row. Try again later."),
                    cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                PerUser(context, "RateLimits:RequestsPerMinute", 300, TimeSpan.FromMinutes(1)));

            // Every upload costs money at OpenAI
            options.AddPolicy(StatementImportController.UploadRateLimit, context =>
                PerUser(context, "RateLimits:StatementUploadsPerHour", 10, TimeSpan.FromHours(1)));
        });
    }

    private static RateLimitPartition<string> PerUser(HttpContext context, string setting, int fallback, TimeSpan window)
    {
        var user = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (user is null)
            return RateLimitPartition.GetNoLimiter(string.Empty);

        var limit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue(setting, fallback);
        return RateLimitPartition.GetFixedWindowLimiter(user, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = window
        });
    }
}
