using NossoSabor.Application.Common;

namespace NossoSabor.Application.Images;

public static class ImageErrors
{
    public static readonly Error TooLarge =
        Error.Validation("image.too_large", "A imagem deve ter até 5 MB.");

    public static readonly Error UnsupportedFormat =
        Error.Validation("image.unsupported", "Formato não suportado. Use JPG, PNG, WEBP ou GIF.");

    public static readonly Error Unreadable =
        Error.Validation("image.unreadable", "Não foi possível ler a imagem. Tente outra foto.");

    public static readonly Error StorageUnavailable =
        Error.Unavailable("image.storage_unavailable", "O serviço de fotos não respondeu. Tente de novo em alguns minutos.");
}
