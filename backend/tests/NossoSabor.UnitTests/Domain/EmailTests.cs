using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Create_NormalizaParaMinusculoSemEspacos() =>
        Assert.Equal("edson@nossosabor.dev", Email.Create("  Edson@NossoSabor.dev ").Value);

    [Theory]
    [InlineData("")]
    [InlineData("sem-arroba")]
    [InlineData("nome <a@b.com>")]
    public void Create_ComFormatoInvalido_LancaDomainException(string value) =>
        Assert.Throws<DomainException>(() => Email.Create(value));
}
