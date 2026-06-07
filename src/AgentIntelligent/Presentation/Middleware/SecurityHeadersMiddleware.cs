namespace AgentIntelligent.Presentation.Middleware;

/// <summary>
/// Adds HTTP security headers to every response.
/// Must be registered before <c>UseAuthentication</c> in the pipeline.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"]        = "DENY";
        ctx.Response.Headers["Referrer-Policy"]        = "strict-origin-when-cross-origin";

        // HSTS only in production — avoids breaking local HTTP dev server.
        var env = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>();
        if (!env.IsDevelopment())
            ctx.Response.Headers["Strict-Transport-Security"] = "max-age=63072000; includeSubDomains";

        await next(ctx);
    }
}
