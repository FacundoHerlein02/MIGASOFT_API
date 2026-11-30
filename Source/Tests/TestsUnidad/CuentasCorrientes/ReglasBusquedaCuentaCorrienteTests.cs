using BizCuentasCorrientes.Domain;

namespace TestsUnidad.CuentasCorrientes;

public class ReglasBusquedaCuentaCorrienteTests
{
    [Theory]
    [InlineData("ab", 10)]
    [InlineData("  ab  ", 10)]
    [InlineData("ab", 1)]
    [InlineData("ab", ReglasBusquedaCuentaCorriente.LimiteMaximo)]
    public void Es_valida_con_texto_minimo_y_limite_dentro_del_rango(string texto, int limite) =>
        ReglasBusquedaCuentaCorriente.EsValida(texto, limite).ShouldBeTrue();

    [Theory]
    [InlineData(null, 10)]
    [InlineData("", 10)]
    [InlineData("   ", 10)]
    [InlineData(" a ", 10)]
    public void Rechaza_texto_vacio_o_mas_corto_que_el_minimo(string? texto, int limite) =>
        ReglasBusquedaCuentaCorriente.EsValida(texto, limite).ShouldBeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ReglasBusquedaCuentaCorriente.LimiteMaximo + 1)]
    public void Rechaza_limite_fuera_del_rango(int limite) =>
        ReglasBusquedaCuentaCorriente.EsValida("ab", limite).ShouldBeFalse();
}
