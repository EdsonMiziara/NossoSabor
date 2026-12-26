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
    /// Pede para refazer as páginas prontas do site depois que o conteúdo muda. Volta na hora: o aviso sai em segundo
    /// plano, e uma falha vai para o log, sem desfazer o que já foi salvo.
    /// </summary>
    void RequestRebuild();
}

/// <summary>Os e-mails que o site manda para o dono de uma conta.</summary>
public interface IAccountMailer
{
    /// <summary>Falso enquanto o serviço de e-mail não está configurado.</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Coloca o e-mail na fila e volta na hora, para o tempo de resposta não revelar se a conta existe.
    /// Uma falha de envio vai para o log. Sem serviço configurado, não faz nada.
    /// </summary>
    void Queue(AccountEmail email);
}

/// <summary>Sem o nome da pessoa: quem se cadastra com o e-mail de outra escolheria o texto que ela recebe.</summary>
/// <param name="Purpose">O que o link faz, ou null para o aviso de que o e-mail da conta mudou.</param>
public sealed record AccountEmail(EmailLinkPurpose? Purpose, Email To, string? Code)
{
    public static AccountEmail WithLink(EmailLinkPurpose purpose, Email to, string code) => new(purpose, to, code);

    public static AccountEmail EmailChangedNotice(Email previous) => new(null, previous, null);
}

public sealed record ImageFormat(string ContentType, string Extension)
{
    public static readonly ImageFormat Jpeg = new("image/jpeg", ".jpg");
    public static readonly ImageFormat Png = new("image/png", ".png");
    public static readonly ImageFormat Webp = new("image/webp", ".webp");
    public static readonly ImageFormat Gif = new("image/gif", ".gif");
}
