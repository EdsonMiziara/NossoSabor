using NossoSabor.Application.Common;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Abstractions;

/// <summary>Quem está fazendo a requisição (preenchido pela camada web a partir do token).</summary>
public interface ICurrentUser
{
    UserId? Id { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string passwordHash, string password);
}

public sealed record AccessToken(string Value, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateFor(User user);
}

public interface IImageStorage
{
    /// <summary>Salva a imagem e devolve a URL pública (absoluta ou relativa à API), ou o motivo da falha.</summary>
    Task<Result<string>> SaveAsync(Stream content, ImageFormat format, CancellationToken cancellationToken = default);

    /// <summary>Remove a imagem se ela pertencer a este storage; URLs externas são ignoradas.
    /// Uma falha do serviço de fotos vai para o log, sem desfazer o que já foi salvo.</summary>
    Task DeleteAsync(string url, CancellationToken cancellationToken = default);
}

public interface IGeocoder
{
    /// <summary>Busca as coordenadas de um endereço; null se não encontrar ou se o serviço falhar.</summary>
    Task<Coordinates?> FindAsync(string address, string? city, CancellationToken cancellationToken = default);
}

public interface ISitePublisher
{
    /// <summary>
    /// Pede para refazer as páginas prontas do site depois que o conteúdo muda. Uma falha vai para o log,
    /// sem desfazer o que já foi salvo; por isso também não aceita cancelamento.
    /// </summary>
    Task RequestRebuildAsync();
}

public sealed record ImageFormat(string ContentType, string Extension)
{
    public static readonly ImageFormat Jpeg = new("image/jpeg", ".jpg");
    public static readonly ImageFormat Png = new("image/png", ".png");
    public static readonly ImageFormat Webp = new("image/webp", ".webp");
    public static readonly ImageFormat Gif = new("image/gif", ".gif");
}
