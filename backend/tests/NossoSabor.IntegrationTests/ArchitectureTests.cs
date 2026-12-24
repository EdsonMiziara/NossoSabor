using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using NossoSabor.Application.Images;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Infrastructure.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace NossoSabor.IntegrationTests;

/// <summary>Garante que as dependências entre camadas apontem sempre para o domínio.</summary>
public sealed class ArchitectureTests
{
    private static readonly System.Reflection.Assembly Domain = typeof(Restaurant).Assembly;
    private static readonly System.Reflection.Assembly Application = typeof(ImageService).Assembly;
    private static readonly System.Reflection.Assembly Infrastructure = typeof(AppDbContext).Assembly;
    private static readonly System.Reflection.Assembly Api = typeof(Program).Assembly;

    private static readonly Architecture Architecture =
        new ArchLoader().LoadAssemblies(Domain, Application, Infrastructure, Api).Build();

    [Fact]
    public void Domain_NaoDependeDasOutrasCamadas() =>
        Types().That().ResideInAssembly(Domain)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Application, Infrastructure, Api))
            .Check(Architecture);

    [Fact]
    public void Application_NaoDependeDeInfrastructureNemDaApi() =>
        Types().That().ResideInAssembly(Application)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Infrastructure, Api))
            .Check(Architecture);

    [Fact]
    public void Infrastructure_NaoDependeDaApi() =>
        Types().That().ResideInAssembly(Infrastructure)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Api))
            .Check(Architecture);
}
