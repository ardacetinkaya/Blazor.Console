using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Blazor.CommandLine;

public static class ApplicationBuilderExtensions
{
    // Keep the original overload for existing hosts. Assets no longer require a writable web root.
    public static IApplicationBuilder UseCommandLine(this IApplicationBuilder app, string webRootPath)
        => app.UseCommandLine();

    public static IApplicationBuilder UseCommandLine(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var (resource, contentType) = context.Request.Path.Value switch
            {
                "/Blazor.CommandLine/styles.css" => ("blazor:css:styles.css", "text/css"),
                "/Blazor.CommandLine/terminal.js" => ("blazor:js:terminal.js", "text/javascript"),
                _ => (null, null)
            };
            if (resource == null || !HttpMethods.IsGet(context.Request.Method))
            {
                await next(context);
                return;
            }

            using var stream = typeof(ApplicationBuilderExtensions).Assembly.GetManifestResourceStream(resource);
            context.Response.ContentType = contentType + "; charset=utf-8";
            await stream.CopyToAsync(context.Response.Body, context.RequestAborted);
        });
    }
}
