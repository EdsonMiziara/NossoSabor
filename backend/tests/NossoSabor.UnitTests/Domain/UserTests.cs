using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Domain;

public class UserTests
{
    private static User Member() => User.Register(Email.Create("a@exemplo.com"), "Ana", "hash", DateTime.UnixEpoch);

    private static User SuperAdmin()
    {
        var user = User.RegisterAuthor(Email.Create("dono@exemplo.com"), "Dono", "hash", DateTime.UnixEpoch);
        user.PromoteToSuperAdmin();
        return user;
    }

    [Fact]
    public void Register_PeloCadastroPublico_NasceSemPermissao() => Assert.Equal(UserRole.Member, Member().Role);

    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData((UserRole)99)]
    public void ChangeRole_ParaSuperAdminOuPapelInexistente_Recusa(UserRole role)
    {
        var user = Member();

        Assert.Equal("role.invalid", Assert.Throws<DomainException>(() => user.ChangeRole(role)).Code);
        Assert.Equal(UserRole.Member, user.Role);
    }

    [Fact]
    public void SuperAdmin_NaoPodeSerRebaixadoNemBloqueado()
    {
        var owner = SuperAdmin();

        Assert.Throws<DomainException>(() => owner.ChangeRole(UserRole.Member));
        Assert.Throws<DomainException>(owner.Block);
        Assert.Equal((UserRole.SuperAdmin, false), (owner.Role, owner.IsBlocked));
    }

    [Fact]
    public void PromoteToSuperAdmin_ContaComum_Recusa() =>
        Assert.Throws<DomainException>(Member().PromoteToSuperAdmin);

    [Fact]
    public void Block_EncerraAsSessoes()
    {
        var user = Member();
        var stamp = user.SecurityStamp;

        user.Block();

        Assert.True(user.IsBlocked);
        Assert.NotEqual(stamp, user.SecurityStamp);
    }
}
