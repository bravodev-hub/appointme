namespace AppointMe.Api.Frontend;

public static class FrontendExtensions
{
    // The name of a file in this folder contains a hash of its content, so the file behind a name never changes.
    private const string HashedFilesPath = "/assets";

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseAppointMeFrontendFiles()
        {
            return app.UseStaticFiles(
                new StaticFileOptions
                {
                    OnPrepareResponse = file =>
                        file.Context.Response.Headers.CacheControl = file.Context.Request.Path.StartsWithSegments(
                            HashedFilesPath
                        )
                            ? "public, max-age=31536000, immutable"
                            : "no-cache",
                }
            );
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapAppointMeFrontend()
        {
            // Without this, an unknown API address gets the page below, with a 200.
            endpoints
                .MapFallback("/api/{**rest}", () => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound))
                .DisableCookieRedirect();
            endpoints.MapFallbackToFile("index.html").AllowAnonymous();

            return endpoints;
        }
    }
}
