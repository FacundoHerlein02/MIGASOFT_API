using BizCore.Validations;

namespace TestsUnidad.Core;

public class CuitTests
{
    [Theory]
    [InlineData("20-12345678-6")]
    [InlineData("20123456786")]
    [InlineData(" 20123456786 ")]
    [InlineData("23-10101010-4")]
    public void Acepta_un_CUIT_con_verificador_correcto_con_o_sin_guiones(string cuit) =>
        Cuit.EsValido(cuit).ShouldBeTrue();

    [Theory]
    [InlineData("20-12345678-5")]
    [InlineData("2012345678")]
    [InlineData("201234567861")]
    [InlineData("20-1234567A-6")]
    [InlineData("")]
    [InlineData(null)]
    public void Rechaza_verificador_incorrecto_largo_distinto_de_11_o_letras(string? cuit) =>
        Cuit.EsValido(cuit).ShouldBeFalse();

    [Fact]
    public void Normalizar_saca_guiones_y_espacios_de_los_extremos() =>
        Cuit.Normalizar(" 20-12345678-6 ").ShouldBe("20123456786");

    [Fact]
    public void Si_el_resto_es_1_el_CUIT_no_existe()
    {
        // 0300000000: suma ponderada 4*3 = 12 → resto 1 → 11 - 1 = 10, que no es un dígito.
        Cuit.CalcularVerificador("03000000000").ShouldBeNull();
        Cuit.EsValido("03000000000").ShouldBeFalse();
    }

    [Fact]
    public void Si_el_resto_es_0_el_verificador_es_0() =>
        // 2300000000: 5*2 + 4*3 = 22 → resto 0.
        Cuit.CalcularVerificador("23000000000").ShouldBe(0);
}
