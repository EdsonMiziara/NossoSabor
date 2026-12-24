using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;

namespace NossoSabor.Application.Images;

public sealed class ImageService(IImageStorage storage)
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<Result<string>> UploadAsync(Stream content, long length, CancellationToken cancellationToken = default)
    {
        if (length is <= 0 or > MaxBytes) return ImageErrors.TooLarge;

        // Detecta o formato pelos "magic bytes" em vez de confiar no Content-Type enviado pelo cliente.
        var format = await DetectFormatAsync(content, cancellationToken);
        if (format is null) return ImageErrors.UnsupportedFormat;

        return await storage.SaveAsync(content, format, cancellationToken);
    }

    private static async Task<ImageFormat?> DetectFormatAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        stream.Position = 0;

        return header switch
        {
            _ when read < 4 => null,
            [0xFF, 0xD8, 0xFF, ..] => ImageFormat.Jpeg,
            [0x89, 0x50, 0x4E, 0x47, ..] => ImageFormat.Png,
            [0x47, 0x49, 0x46, 0x38, ..] => ImageFormat.Gif,
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50] when read == 12 => ImageFormat.Webp,
            _ => null,
        };
    }
}
