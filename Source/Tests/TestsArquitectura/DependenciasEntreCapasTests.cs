namespace TestsArquitectura;

/// <summary>
/// Regla de dependencias de Clean Architecture (AGENTS.md §1 y §4): las dependencias apuntan hacia adentro.
/// Se verifica sobre los ensamblados compilados, así que detecta un uso real, no solo un ProjectReference.
/// </summary>
public class DependenciasEntreCapasTests
{
    // Frameworks e infraestructura que el dominio nunca puede conocer.
    private static readonly string[] FrameworksProhibidosEnBusiness =
        [
            "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Microsoft.Data.SqlClient", "FluentValidation", "Serilog",
            "Polly", "Microsoft.Extensions.Resilience", "Microsoft.Extensions.Http"
        ];

    public static TheoryData<string> Business => [.. Ensamblados.Business.Select(a => a.GetName().Name!)];

    public static TheoryData<string> DataClass => [.. Ensamblados.DataClass.Select(a => a.GetName().Name!)];

    [Fact]
    public void Se_encuentran_los_ensamblados_de_todas_las_capas()
    {
        Ensamblados.Business.Select(a => a.GetName().Name).ShouldContain("BizCore");
        Ensamblados.DataClass.Select(a => a.GetName().Name).ShouldContain("DCCore");
    }

    // Control positivo: si la detección no viera las referencias reales, todas las reglas de abajo pasarían en vacío.
    [Fact]
    public void Se_detectan_las_referencias_que_si_existen()
    {
        Ensamblados.Referencias(Ensamblados.PorNombre("BizClientes")).ShouldContain("BizCuentasCorrientes");
        Ensamblados.Referencias(Ensamblados.PorNombre("DCCore")).ShouldContain("Microsoft.EntityFrameworkCore");
    }

    [Theory]
    [MemberData(nameof(Business))]
    public void Business_no_conoce_frameworks_ni_infraestructura(string ensamblado)
    {
        var capasExternas = Ensamblados.DataClass.Select(a => a.GetName().Name!).Append(Ensamblados.ApiWeb.GetName().Name!);

        var violaciones = Ensamblados.Referencias(Ensamblados.PorNombre(ensamblado))
            .Where(r => FrameworksProhibidosEnBusiness.Any(f => r.StartsWith(f, StringComparison.Ordinal)) || capasExternas.Contains(r));

        violaciones.ShouldBeEmpty($"{ensamblado} es dominio: no puede usar EF Core, ASP.NET, FluentValidation, Polly, DataClass ni ApiWeb.");
    }

    [Theory]
    [MemberData(nameof(DataClass))]
    public void DataClass_no_conoce_la_presentacion(string ensamblado)
    {
        var violaciones = Ensamblados.Referencias(Ensamblados.PorNombre(ensamblado))
            .Where(r => r == Ensamblados.ApiWeb.GetName().Name || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));

        violaciones.ShouldBeEmpty($"{ensamblado} es infraestructura: no puede usar ApiWeb ni ASP.NET.");
    }

    [Fact]
    public void BizCore_no_depende_de_ningun_modulo()
    {
        var modulos = Ensamblados.Business.Select(a => a.GetName().Name!).Where(n => n != "BizCore");

        Ensamblados.Referencias(Ensamblados.PorNombre("BizCore")).Intersect(modulos)
            .ShouldBeEmpty("BizCore es el núcleo compartido: todos los módulos dependen de él, nunca al revés.");
    }

    [Fact]
    public void DCCore_solo_conoce_BizCore_del_dominio()
    {
        var modulos = Ensamblados.Business.Select(a => a.GetName().Name!).Where(n => n != "BizCore");

        Ensamblados.Referencias(Ensamblados.PorNombre("DCCore")).Intersect(modulos)
            .ShouldBeEmpty("DCCore es la persistencia compartida: de Business solo referencia BizCore.");
    }

    [Fact]
    public void BizCuentasCorrientes_no_conoce_BizClientes()
    {
        Ensamblados.Referencias(Ensamblados.PorNombre("BizCuentasCorrientes")).ShouldNotContain("BizClientes",
            "La dependencia es BizClientes → BizCuentasCorrientes (el alta de cliente crea su cuenta). " +
            "Al revés cerraría un ciclo: la cuenta conoce al cliente solo por su ClienteId.");
    }
}
