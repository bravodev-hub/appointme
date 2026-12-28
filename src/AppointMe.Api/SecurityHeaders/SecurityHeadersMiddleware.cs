namespace AppointMe.Api.SecurityHeaders;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    // What a page may load and run. Styles allow 'unsafe-inline', because the charts need inline styles.
    private const string ContentSecurityPolicy =
        "default-src 'self'; "
        + "script-src 'self'; "
        + "style-src 'self' 'unsafe-inline'; "
        + "img-src 'self' data:; "
        + "font-src 'self'; "
        + "connect-src 'self'; "
        + "frame-ancestors 'none'; "
        + "object-src 'none'; "
        + "base-uri 'none'; "
        + "form-action 'self'";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(
            static state =>
            {
                var headers = ((HttpContext)state).Response.Headers;

                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Content-Security-Policy"] = ContentSecurityPolicy;
                headers["Cross-Origin-Opener-Policy"] = "same-origin";

                return Task.CompletedTask;
            },
            context
        );

        return next(context);
    }
}
