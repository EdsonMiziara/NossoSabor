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
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <summary>Cadastro público: a conta nasce sempre como usuário comum.</summary>
    public async Task<Result<AuthResult>> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        var email = Email.Create(command.Email);
        if (IsWeak(command.Password)) return AuthErrors.WeakPassword;
        if (await users.ExistsAsync(email, cancellationToken)) return AuthErrors.EmailInUse;

        var user = User.Register(email, command.DisplayName, passwordHasher.Hash(command.Password), clock.GetUtcNow().UtcDateTime);
        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return StartSession(user);
    }

    public async Task<Result<AuthResult>> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var user = await FindByEmailAsync(command.Email, cancellationToken);

        // Mesma mensagem para e-mail inexistente e senha errada: não revela quais e-mails existem.
        if (user is null || !passwordHasher.Verify(user.PasswordHash, command.Password))
            return AuthErrors.InvalidCredentials;

        if (user.IsBlocked) return AuthErrors.Blocked;

        return StartSession(user);
    }

    /// <summary>Encerra as sessões da conta em todos os aparelhos.</summary>
    public async Task<Result> LogoutAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        if (user is null) return AuthErrors.NotAuthenticated;

        user.EndSessions();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>
    /// O papel atual da conta, ou null se a sessão não vale mais. Um token assinado e no prazo ainda pode ter sido
    /// revogado por logout, troca de senha ou bloqueio. O papel vem do banco, e não do token, para que tirar um admin
    /// valha já no próximo pedido.
    /// </summary>
    public async Task<UserRole?> GetActiveSessionRoleAsync(UserId userId, Guid securityStamp, CancellationToken cancellationToken = default) =>
        await users.GetByIdAsync(userId, cancellationToken) is { IsBlocked: false } user && user.SecurityStamp == securityStamp
            ? user.Role
            : null;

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

        if (IsWeak(command.NewPassword)) return AuthErrors.WeakPassword;

        user.ChangePasswordHash(passwordHasher.Hash(command.NewPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return StartSession(user);
    }

    /// <summary>Troca o e-mail de login, com a senha como prova, e devolve um token novo para a sessão atual.</summary>
    public async Task<Result<AuthResult>> ChangeEmailAsync(ChangeEmailCommand command, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        if (user is null) return AuthErrors.NotAuthenticated;

        if (!passwordHasher.Verify(user.PasswordHash, command.CurrentPassword))
            return AuthErrors.WrongCurrentPassword;

        var email = Email.Create(command.NewEmail);
        if (email != user.Email)
        {
            if (await users.ExistsAsync(email, cancellationToken)) return AuthErrors.EmailInUse;
            user.ChangeEmail(email);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return StartSession(user);
    }

    private static bool IsWeak(string? password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < AuthErrors.MinPasswordLength;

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
