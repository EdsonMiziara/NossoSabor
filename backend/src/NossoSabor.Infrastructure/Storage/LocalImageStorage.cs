using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;

namespace NossoSabor.Infrastructure.Storage;

/// <summary>Grava as imagens em disco. Ideal para desenvolvimento local.</summary>
internal sealed class LocalImageStorage(IOptions<StorageOptions> options, TimeProvider clock) : IImageStorage
{
    private readonly LocalStorageOptions _options = options.Value.Local;

    public async Task<Result<string>> SaveAsync(Stream content, ImageFormat format, CancellationToken cancellationToken = default)
    {
        var relativePath = ImageFileName.Create(format, clock);
        var fullPath = Path.Combine(_options.RootPath, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, cancellationToken);

        return $"{_options.RequestPath.TrimEnd('/')}/{relativePath}";
    }

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var prefix = _options.RequestPath.TrimEnd('/') + "/";
        if (!url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return Task.CompletedTask;

        // Termina com a barra para que uma pasta vizinha ("uploads-old") não passe na checagem abaixo.
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_options.RootPath)) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(root, url[prefix.Length..]));

        // Impede path traversal ("../") para fora da pasta de uploads.
        if (fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}

internal static class ImageFileName
{
    public static string Create(ImageFormat format, TimeProvider clock) =>
        $"{clock.GetUtcNow():yyyy/MM}/{Guid.NewGuid():N}{format.Extension}";
}
