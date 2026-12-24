using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.UnitTests.Domain;

public class CoordinatesTests
{
    [Fact]
    public void Create_ArredondaPara6Casas() =>
        Assert.Equal(Coordinates.Create(-19.747235m, -47.938124m), Coordinates.Create(-19.74723501m, -47.93812399m));

    [Theory]
    [InlineData(90.1, 0)]
    [InlineData(-90.1, 0)]
    [InlineData(0, 180.1)]
    [InlineData(0, -180.1)]
    public void Create_ForaDoMapa_LancaDomainException(decimal latitude, decimal longitude)
    {
        var ex = Assert.Throws<DomainException>(() => Coordinates.Create(latitude, longitude));
        Assert.Equal("coordinates.invalid", ex.Code);
    }

    [Fact]
    public void CreateOptional_SemNenhum_RetornaNulo() => Assert.Null(Coordinates.CreateOptional(null, null));

    [Fact]
    public void CreateOptional_ComUmSo_LancaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => Coordinates.CreateOptional(-19.7m, null));
        Assert.Equal("coordinates.incomplete", ex.Code);
    }
}
