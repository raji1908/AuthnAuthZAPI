using System.Diagnostics;

namespace PracticeApi.Middleware;

// Middleware instances are created ONCE, so the constructor takes only singleton-safe services.
// Scoped services would be added as extra parameters on InvokeAsync.
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();          // BEFORE: runs on the way in

        await next(context);                    // run the rest of the pipeline

        sw.Stop();                              // AFTER: runs on the way out
        logger.LogInformation("{Method} {Path} -> {Status} in {Ms} ms",
            context.Request.Method, context.Request.Path,
            context.Response.StatusCode, sw.ElapsedMilliseconds);
    }
}

public static class RequestTimingExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder app)
        => app.UseMiddleware<RequestTimingMiddleware>();
}
