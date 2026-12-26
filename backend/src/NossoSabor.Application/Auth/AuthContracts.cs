using NossoSabor.Application.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Auth;

public sealed record LoginCommand(string Email, string Password);

public sealed record RegisterCommand(string DisplayName, string Email, string Password);

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword);

public sealed record ChangeEmailCommand(string CurrentPassword, string NewEmail);

/// <summary>A conta de quem está logado.</summary>
public sealed record UserDto(
    Guid Id,
    string Email,
    bool EmailConfirmed,
    string DisplayName,
    string? AvatarUrl,
    UserRole Role,
    string? Title,
    string? Bio,
    string? FavoriteCuisine,
    string? FavoriteDish,
    string? InstagramUrl)
{
    public static UserDto From(User user) => new(
        user.Id.Value, user.Email.Value, user.EmailConfirmed, user.DisplayName, user.AvatarUrl, user.Role,
        user.Title, user.Bio, user.FavoriteCuisine, user.FavoriteDish, user.InstagramUrl);
}

public sealed record AuthResult(string Token, DateTime ExpiresAt, UserDto User);

public static class AuthErrors
{
    public const int MinPasswordLength = 8;

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "E-mail ou senha inválidos.");

    public static readonly Error Blocked =
        Error.Unauthorized("auth.blocked", "Esta conta está bloqueada.");

    public static readonly Error EmailInUse =
        Error.Conflict("auth.email_in_use", "Já existe uma conta com este e-mail.");

    public static readonly Error NotAuthenticated =
        Error.Unauthorized("auth.not_authenticated", "Faça login para continuar.");

    public static readonly Error WrongCurrentPassword =
        Error.Validation("auth.wrong_password", "A senha atual está incorreta.");

    public static readonly Error WeakPassword =
        Error.Validation("auth.weak_password", $"A senha deve ter pelo menos {MinPasswordLength} caracteres.");

    public static readonly Error InvalidLink =
        Error.Validation("auth.invalid_link", "Este link não vale mais. Peça um novo.");

    public static readonly Error EmailJustSent =
        Error.Conflict("auth.email_just_sent", "O link acabou de ser enviado. Confira também o spam e espere 2 minutos para pedir outro.");

    public static readonly Error EmailUnavailable =
        Error.Unavailable("auth.email_unavailable", "O envio de e-mails ainda não está disponível no site.");

    internal static bool IsWeak(string? password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength;
}
