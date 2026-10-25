using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.UnitTests.Domain;

public class SlugTests
{
    [Theory]
    [InlineData("Cobbos Café", "cobbos-cafe")]
    [InlineData("Pão & Café São João", "pao-cafe-sao-joao")]
    [InlineData("  I Love Smash!! ", "i-love-smash")]
    public void FromText_RemoveAcentosECaracteresEspeciais(string text, string expected) =>
        Assert.Equal(expected, Slug.FromText(text).Value);

    [Fact]
    public void FromText_SemLetrasOuNumeros_LancaDomainException() =>
        Assert.Throws<DomainException>(() => Slug.FromText("!!!"));

    [Fact]
    public void WithSuffix_AdicionaNumero() =>
        Assert.Equal("cobbos-cafe-2", Slug.FromText("Cobbos Café").WithSuffix(2).Value);

    [Theory]
    [InlineData("Com Maiuscula")]
    [InlineData("-comeca-com-hifen")]
    [InlineData("../etc")]
    public void TryParse_ComFormatoInvalido_RetornaFalso(string value) =>
        Assert.False(Slug.TryParse(value, out _));
}
