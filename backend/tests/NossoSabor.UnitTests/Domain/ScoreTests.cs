using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.UnitTests.Domain;

public class ScoreTests
{
    [Theory]
    [InlineData(0.5)]
    [InlineData(3)]
    [InlineData(4.5)]
    [InlineData(5)]
    public void Create_ComValorValido_CriaNota(decimal value) =>
        Assert.Equal(value, Score.Create(value).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(5.5)]
    [InlineData(4.3)]
    [InlineData(-1)]
    public void Create_ComValorInvalido_LancaDomainException(decimal value)
    {
        var ex = Assert.Throws<DomainException>(() => Score.Create(value));
        Assert.Equal("score.invalid", ex.Code);
    }

    [Fact]
    public void CreateOptional_ComNulo_RetornaNulo() =>
        Assert.Null(Score.CreateOptional(null));

    [Fact]
    public void Notas_ComMesmoValor_SaoIguais() =>
        Assert.Equal(Score.Create(4), Score.Create(4));
}
