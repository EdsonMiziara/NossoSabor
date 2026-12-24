using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Auth;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<AuthResult>> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var user = await FindByEmailAsync(command.Email, cancellationToken);

        // Mesma mensagem para e-mail inexistente e senha errada: não revela quais e-mails existem.
        if (user is null || !passwordHasher.Verify(user.PasswordHash, command.Password))
            return AuthErrors.InvalidCredentials;

        return StartSession(user);
    }

    /// <summary>Encerra as sessões do autor em todos os aparelhos.</summary>
    public async Task<Result> LogoutAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        if (user is null) return AuthErrors.NotAuthenticated;

        user.EndSessions();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>Um token assinado e no prazo ainda pode ter sido revogado por logout ou troca de senha.</summary>
    public async Task<bool> IsSessionActiveAsync(UserId userId, Guid securityStamp, CancellationToken cancellationToken = default) =>
        await users.GetByIdAsync(userId, cancellationToken) is { } user && user.SecurityStamp == securityStamp;

    public async Task<Result<UserDto>> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        return user is null ? AuthErrors.NotAuthenticated : UserDto.From(user);
    }

    /// <summary>Troca a senha, encerra as outras sessões e devolve um token novo para a atual.</summary>
    public async Task<Result<AuthResult>> ChangePasswordAsync(ChangePasswordCommand command, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        if (user is null) return AuthErrors.NotAuthenticated;

        if (!passwordHasher.Verify(user.PasswordHash, command.CurrentPassword))
            return AuthErrors.WrongCurrentPassword;

        if (string.IsNullOrWhiteSpace(command.NewPassword) || command.NewPassword.Length < AuthErrors.MinPasswordLength)
            return AuthErrors.WeakPassword;

        user.ChangePasswordHash(passwordHasher.Hash(command.NewPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return StartSession(user);
    }

    private AuthResult StartSession(User user)
    {
        var token = tokenService.CreateFor(user);
        return new AuthResult(token.Value, token.ExpiresAt, UserDto.From(user));
    }

    private async Task<User?> FindByEmailAsync(string rawEmail, CancellationToken cancellationToken)
    {
        try
        {
            return await users.GetByEmailAsync(Email.Create(rawEmail), cancellationToken);
        }
        catch (DomainException)
        {
            return null; // e-mail mal formatado é tratado como credencial inválida
        }
    }

    private async Task<User?> GetAuthenticatedUserAsync(CancellationToken cancellationToken) =>
        currentUser.Id is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
}
