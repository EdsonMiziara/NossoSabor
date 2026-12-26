using NossoSabor.Application.Accounts;
using NossoSabor.Application.Auth;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Application;

public class EmailLinkServiceTests
{
    private const string Password = "SenhaForte123";
    private const string NewPassword = "OutraSenha456";

    private readonly FakeUserRepository _users = new();
    private readonly FakeEmailLinkRepository _links = new();
    private readonly FakeMailer _mailer = new() { IsEnabled = true };
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly AuthService _auth;
    private readonly EmailLinkService _sut;

    public EmailLinkServiceTests()
    {
        var issuer = new EmailLinkIssuer(_links, _clock);
        _auth = new AuthService(_users, _hasher, new FakeTokenService(), _currentUser, issuer, _mailer, _unitOfWork, _clock);
        _sut = new EmailLinkService(_users, issuer, _mailer, _hasher, _currentUser, _unitOfWork);
    }

    [Fact]
    public async Task Cadastro_EnviaOLinkEEleConfirmaUmaVezSo()
    {
        var user = await RegisterAsync();
        Assert.False(user.EmailConfirmed);

        var code = LastCode(EmailLinkPurpose.ConfirmEmail);
        Assert.DoesNotContain(_links.Links, l => l.CodeHash == code);

        Assert.False((await _sut.ConfirmEmailAsync(new EmailCodeCommand(code))).Value.EmailChanged);
        Assert.True(user.EmailConfirmed);
        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ConfirmEmailAsync(new EmailCodeCommand(code))).Error);
    }

    [Fact]
    public async Task Cadastro_SemServicoDeEmail_FuncionaSemLink()
    {
        _mailer.IsEnabled = false;

        await RegisterAsync();

        Assert.Empty(_links.Links);
        Assert.Empty(_mailer.Sent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("inventado")]
    public async Task Codigo_Desconhecido_EhRecusado(string? code)
    {
        await RegisterAsync();

        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ConfirmEmailAsync(new EmailCodeCommand(code!))).Error);
        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code!, NewPassword))).Error);
    }

    [Fact]
    public async Task LinkDeConfirmacao_NaoServeParaTrocarASenha()
    {
        await RegisterAsync();
        var code = LastCode(EmailLinkPurpose.ConfirmEmail);

        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, NewPassword))).Error);
    }

    [Fact]
    public async Task EsqueciASenha_TrocaASenhaEEncerraAsSessoes()
    {
        var user = await RegisterAsync();
        var stamp = user.SecurityStamp;
        var code = await ForgotAsync(user);

        Assert.True((await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, NewPassword))).IsSuccess);

        Assert.True(_hasher.Verify(user.PasswordHash, NewPassword));
        Assert.NotEqual(stamp, user.SecurityStamp);
        Assert.True(user.EmailConfirmed);
        Assert.Empty(_links.Links);
        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, Password))).Error);
    }

    [Fact]
    public async Task EsqueciASenha_SenhaCurta_NaoGastaOLink()
    {
        var user = await RegisterAsync();
        var code = await ForgotAsync(user);

        Assert.Equal(AuthErrors.WeakPassword, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, "123"))).Error);
        Assert.True((await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, NewPassword))).IsSuccess);
    }

    [Fact]
    public async Task EsqueciASenha_ContaInexistenteOuBloqueada_RespondeIgualSemEnviar()
    {
        var user = await RegisterAsync();
        user.Block();
        _mailer.Sent.Clear();

        Assert.True((await _sut.RequestPasswordResetAsync(new ForgotPasswordCommand(user.Email.Value))).IsSuccess);
        Assert.True((await _sut.RequestPasswordResetAsync(new ForgotPasswordCommand("ninguem@exemplo.com"))).IsSuccess);

        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task Link_DeContaBloqueadaDepoisDoEnvio_EhRecusado()
    {
        var user = await RegisterAsync();
        var code = await ForgotAsync(user);
        user.Block();

        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, NewPassword))).Error);
    }

    [Theory]
    [InlineData(59, true)]
    [InlineData(60, false)]
    public async Task EsqueciASenha_LinkValeUmaHora(int minutes, bool valid)
    {
        var user = await RegisterAsync();
        var code = await ForgotAsync(user);
        _clock.Now += TimeSpan.FromMinutes(minutes);

        Assert.Equal(valid, (await _sut.ResetPasswordAsync(new ResetPasswordCommand(code, NewPassword))).IsSuccess);
    }

    [Fact]
    public async Task PedirDeNovo_EsperaDoisMinutosECancelaOLinkAnterior()
    {
        var user = await RegisterAsync();
        _currentUser.Id = user.Id;
        var first = LastCode(EmailLinkPurpose.ConfirmEmail);

        Assert.Equal(AuthErrors.EmailJustSent, (await _sut.ResendConfirmationAsync()).Error);
        _clock.Now += EmailLink.ResendInterval;
        Assert.True((await _sut.ResendConfirmationAsync()).IsSuccess);

        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ConfirmEmailAsync(new EmailCodeCommand(first))).Error);
        Assert.True((await _sut.ConfirmEmailAsync(new EmailCodeCommand(LastCode(EmailLinkPurpose.ConfirmEmail)))).IsSuccess);
    }

    [Fact]
    public async Task TrocaDeEmail_SoValeDepoisDeAbrirOLinkEAvisaOEnderecoAntigo()
    {
        var user = await RegisterAsync();
        _currentUser.Id = user.Id;
        var oldEmail = user.Email;

        var requested = await _auth.ChangeEmailAsync(new ChangeEmailCommand(Password, "nova@exemplo.com"));
        Assert.Equal(oldEmail.Value, requested.Value.User.Email);

        var confirmed = await _sut.ConfirmEmailAsync(new EmailCodeCommand(LastCode(EmailLinkPurpose.ChangeEmail)));

        Assert.True(confirmed.Value.EmailChanged);
        Assert.Equal(("nova@exemplo.com", true), (user.Email.Value, user.EmailConfirmed));
        Assert.Equal((null, oldEmail), (_mailer.Sent[^1].Purpose, _mailer.Sent[^1].To));
        Assert.Empty(_links.Links);
    }

    [Fact]
    public async Task TrocaDeEmail_EnderecoOcupadoEnquantoIsso_Recusa()
    {
        var user = await RegisterAsync();
        _currentUser.Id = user.Id;
        await _auth.ChangeEmailAsync(new ChangeEmailCommand(Password, "nova@exemplo.com"));
        var code = LastCode(EmailLinkPurpose.ChangeEmail);
        await RegisterAsync("nova@exemplo.com");

        Assert.Equal(AuthErrors.EmailInUse, (await _sut.ConfirmEmailAsync(new EmailCodeCommand(code))).Error);
    }

    [Fact]
    public async Task TrocarASenha_CancelaATrocaDeEmailPendente()
    {
        var user = await RegisterAsync();
        _currentUser.Id = user.Id;
        await _auth.ChangeEmailAsync(new ChangeEmailCommand(Password, "invasor@exemplo.com"));
        var code = LastCode(EmailLinkPurpose.ChangeEmail);

        await _auth.ChangePasswordAsync(new ChangePasswordCommand(Password, NewPassword));

        Assert.Equal(AuthErrors.InvalidLink, (await _sut.ConfirmEmailAsync(new EmailCodeCommand(code))).Error);
        Assert.Equal(EmailLinkPurpose.ConfirmEmail, Assert.Single(_links.Links).Purpose);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Permissao_ParaEmailNaoConfirmado_SoSemServicoDeEmail(bool mailerEnabled, bool allowed)
    {
        _mailer.IsEnabled = mailerEnabled;
        var user = await RegisterAsync();
        var accounts = new AccountService(_users, _mailer, _unitOfWork);

        var result = await accounts.ChangeRoleAsync(user.Id.Value, new ChangeRoleCommand(UserRole.Moderator));

        Assert.Equal(allowed ? null : AccountErrors.EmailNotConfirmed, result.Error);
        Assert.Equal(allowed ? UserRole.Moderator : UserRole.Member, user.Role);
        Assert.True((await accounts.ChangeRoleAsync(user.Id.Value, new ChangeRoleCommand(UserRole.Member))).IsSuccess);
    }

    private async Task<User> RegisterAsync(string email = "ana@exemplo.com")
    {
        Assert.True((await _auth.RegisterAsync(new RegisterCommand("Ana", email, Password))).IsSuccess);
        return _users.Users.Single(u => u.Email.Value == email);
    }

    private async Task<string> ForgotAsync(User user)
    {
        await _sut.RequestPasswordResetAsync(new ForgotPasswordCommand(user.Email.Value));
        return LastCode(EmailLinkPurpose.ResetPassword);
    }

    private string LastCode(EmailLinkPurpose purpose) => _mailer.Sent.Last(m => m.Purpose == purpose).Code!;
}
