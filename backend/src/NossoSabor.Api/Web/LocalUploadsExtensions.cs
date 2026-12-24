using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using NossoSabor.Infrastructure.Storage;

namespace NossoSabor.Api.Web;

internal static class LocalUploadsExtensions
{
    /// <summary>
    /// Serve as fotos gravadas em disco. É preciso quando a pasta fica fora de wwwroot,
    /// como no App Service, onde cada deploy substitui o wwwroot.
    /// </summary>
    public static void UseLocalUploads(this WebApplication app, Action<StaticFileResponseContext> onPrepareResponse)
    {
        var storage = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value;
        if (storage.Provider != StorageProvider.Local) return;

        var root = Directory.CreateDirectory(storage.Local.RootPath).FullName;

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(root),
            RequestPath = storage.Local.RequestPath.TrimEnd('/'),
            OnPrepareResponse = onPrepareResponse,
        });
    }
}
