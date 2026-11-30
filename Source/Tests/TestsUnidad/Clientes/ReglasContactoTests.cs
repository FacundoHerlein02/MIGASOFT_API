using BizClientes.Domain;

namespace TestsUnidad.Clientes;

/// <summary>Validación y normalización del valor de un contacto según el formato de su tipo.</summary>
public class ReglasContactoTests
{
    [Theory]
    [InlineData("Juan@Mail.com", "juan@mail.com")]
    [InlineData("  ventas@empresa.com.ar  ", "ventas@empresa.com.ar")]
    public void Email_valido_se_guarda_en_minusculas_y_sin_espacios(string valor, string esperado) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Email).ShouldBe(esperado);

    [Theory]
    [InlineData("sin-arroba")]
    [InlineData("Juan <juan@mail.com>")]
    [InlineData("")]
    public void Email_invalido_o_con_nombre_visible_se_rechaza(string valor) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Email).ShouldBeNull();

    [Theory]
    [InlineData("(011) 4555-1234", "01145551234")]
    [InlineData("+54 9 11 5555.1234", "5491155551234")]
    [InlineData("123456", "123456")]
    public void Telefono_se_guarda_solo_con_los_digitos(string valor, string esperado) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Telefono).ShouldBe(esperado);

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567890123456")]
    [InlineData("011-4555-ABCD")]
    public void Telefono_con_letras_o_fuera_de_6_a_15_digitos_se_rechaza(string valor) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Telefono).ShouldBeNull();

    [Theory]
    [InlineData("www.empresa.com", "https://www.empresa.com/")]
    [InlineData("http://empresa.com.ar/contacto", "http://empresa.com.ar/contacto")]
    public void Web_agrega_https_si_falta(string valor, string esperado) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Web).ShouldBe(esperado);

    [Theory]
    [InlineData("ftp://empresa.com")]
    [InlineData("localhost")]
    public void Web_que_no_es_http_o_sin_dominio_con_punto_se_rechaza(string valor) =>
        ReglasContacto.Normalizar(valor, FormatoContacto.Web).ShouldBeNull();

    [Fact]
    public void Texto_libre_se_guarda_en_minusculas_y_vacio_se_rechaza()
    {
        ReglasContacto.Normalizar("  Pedir Por Juan ", FormatoContacto.Texto).ShouldBe("pedir por juan");
        ReglasContacto.Normalizar("   ", FormatoContacto.Texto).ShouldBeNull();
    }
}
