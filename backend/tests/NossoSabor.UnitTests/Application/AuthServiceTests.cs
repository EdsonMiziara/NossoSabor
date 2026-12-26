using NossoSabor.Application.Auth;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Application;

public class AuthServiceTests
{
    private const string Password = "SenhaForte123";

    private readonly FakeUserRepository _users = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AuthService _sut;
    private readonly User _edson;

    public AuthServiceTests()
    {
        _edson = User.Register(Email.Create("edson@nossosabor.dev"), "Edson", _hasher.Hash(Password), DateTime.UtcNow);
        _users.Add(_edson);
        _sut = new AuthService(_users, _hasher, new FakeTokenService(), _currentUser,
            new EmailLinkIssuer(new FakeEmailLinkRepository(), TimeProvider.System), new FakeMailer(), _unitOfWork, TimeProvider.System);
    }

    [Fact]
    public async Task Login_ComCredenciaisCorretas_RetornaToken()
    {
        var result = await _sut.LoginAsync(new LoginCommand("EDSON@nossosabor.dev", Password));

        Assert.True(result.IsSuccess);
        Assert.Equal($"token-for-{_edson.Id}", result.Value.Token);
        Assert.Equal("Edson", result.Value.User.DisplayName);
    }

    [Theory]
    [InlineData("edson@nossosabor.dev", "errada")]
    [InlineData("ninguem@nossosabor.dev", Password)]
    [InlineData("email-invalido", Password)]
    public async Task Login_ComCredenciaisInvalidas_RetornaMesmoErro(string email, string password)
    {
        var result = await _sut.LoginAsync(new LoginCommand(email, password));

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task ChangePassword_ComSenhaAtualCorreta_TrocaHashEEncerraAsOutrasSessoes()
    {
        _currentUser.Id = _edson.Id;
        var oldStamp = _edson.SecurityStamp;

        var result = await _sut.ChangePasswordAsync(new ChangePasswordCommand(Password, "NovaSenha456"));

        Assert.True(result.IsSuccess);
        Assert.True(_hasher.Verify(_edson.PasswordHash, "NovaSenha456"));
        Assert.Null(await _sut.GetActiveSessionRoleAsync(_edson.Id, oldStamp));
        Assert.NotNull(await _sut.GetActiveSessionRoleAsync(_edson.Id, _edson.SecurityStamp));
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Logout_EncerraAsSessoesESalva()
    {
        _currentUser.Id = _edson.Id;
        var oldStamp = _edson.SecurityStamp;

        var result = await _sut.LogoutAsync();

        Assert.True(result.IsSuccess);
        Assert.Null(await _sut.GetActiveSessionRoleAsync(_edson.Id, oldStamp));
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task ChangePassword_ComSenhaAtualErrada_NaoAltera()
    {
        _currentUser.Id = _edson.Id;

        var result = await _sut.ChangePasswordAsync(new ChangePasswordCommand("errada", "NovaSenha456"));

        Assert.Equal(AuthErrors.WrongCurrentPassword, result.Error);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task ChangePassword_ComSenhaCurta_RetornaErro()
    {
        _currentUser.Id = _edson.Id;

        var result = await _sut.ChangePasswordAsync(new ChangePasswordCommand(Password, "123"));

        Assert.Equal(AuthErrors.WeakPassword, result.Error);
    }

    [Fact]
    public async Task ChangePassword_SemUsuarioLogado_RetornaNaoAutenticado()
    {
        var result = await _sut.ChangePasswordAsync(new ChangePasswordCommand(Password, "NovaSenha456"));

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }
}
