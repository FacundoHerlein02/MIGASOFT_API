using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace TestsArquitectura;

/// <summary>
/// Convenciones de AGENTS.md §4 a nivel de tipos. Si un patrón no encuentra ningún tipo, ArchUnitNET falla:
/// así un namespace renombrado no deja la regla vacía sin que nadie se entere.
/// </summary>
public class ConvencionesDeTiposTests
{
    private const string Puertos = @"^Biz\w+\.Interfaces$";

    [Fact]
    public void Los_puertos_son_solo_interfaces() =>
        Types().That().ResideInNamespaceMatching(Puertos)
            .Should().Be(Interfaces())
            .Because("los tipos de entrada y salida de un puerto van en Commands, QueryResults o Domain")
            .Check(Ensamblados.Arquitectura);

    [Fact]
    public void El_dominio_no_usa_puertos() =>
        Types().That().ResideInNamespaceMatching(@"^Biz\w+\.Domain$")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(Puertos))
            .Because("Domain son reglas puras, sin I/O: la lectura y la escritura las orquesta el caso de uso")
            .Check(Ensamblados.Arquitectura);

    [Fact]
    public void Los_controllers_no_usan_la_infraestructura() =>
        Types().That().ResideInNamespaceMatching(@"^ApiWeb\.Controllers")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^DC\w+"))
            .Because("un controller solo orquesta casos de uso; repositorios y AppDbContext se resuelven por DI en Program.cs")
            .Check(Ensamblados.Arquitectura);
}
