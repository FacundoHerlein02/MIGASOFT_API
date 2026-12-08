using BizSeguridad.Domain;

namespace TestsUnidad.Seguridad;

/// <summary>Qué clave se acepta (criterio NIST: largo, sin reglas de combinación) y cómo es la temporal.</summary>
public class PoliticaClaveTests
{
    [Theory]
    [InlineData("123456789", false)]
    [InlineData("1234567890", true)]
    [InlineData("una frase con espacios", true)]
    public void Pide_al_menos_10_caracteres(string clave, bool valida)
    {
        var resultado = PoliticaClave.Validar(clave, "jperez");

        resultado.IsSuccess.ShouldBe(valida);
        if (!valida)
            resultado.Errors.Single().Code.ShouldBe("SEG_CLAVE_LONGITUD");
    }

    [Fact]
    public void Acepta_hasta_128_caracteres()
    {
        PoliticaClave.Validar(new string('a', 128), "jperez").IsSuccess.ShouldBeTrue();
        PoliticaClave.Validar(new string('a', 129), "jperez").Errors.Single().Code.ShouldBe("SEG_CLAVE_LONGITUD");
    }

    [Fact]
    public void Cuenta_caracteres_no_unidades_de_UTF16()
    {
        // Cada emoji ocupa dos unidades de UTF-16: nueve emojis son nueve caracteres, no dieciocho.
        PoliticaClave.Validar(string.Concat(Enumerable.Repeat("🥐", 9)), "jperez").IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("jperez2026!!")]
    [InlineData("mi clave es JPerez")]
    public void Rechaza_la_que_contiene_el_nombre_de_usuario_sin_importar_mayusculas(string clave)
    {
        PoliticaClave.Validar(clave, "jperez").Errors.Single().Code.ShouldBe("SEG_CLAVE_CONTIENE_USUARIO");
    }

    [Fact]
    public void Devuelve_todos_los_errores_juntos()
    {
        PoliticaClave.Validar("jperez", "jperez").Errors.Select(e => e.Code)
            .ShouldBe(["SEG_CLAVE_LONGITUD", "SEG_CLAVE_CONTIENE_USUARIO"], ignoreOrder: true);
    }

    [Fact]
    public void La_temporal_tiene_tres_bloques_de_cuatro_sin_caracteres_que_se_confunden()
    {
        for (var i = 0; i < 200; i++)
        {
            var clave = GeneradorClaveTemporal.Generar();

            clave.ShouldMatch("^[A-Za-z2-9]{4}-[A-Za-z2-9]{4}-[A-Za-z2-9]{4}$");
            clave.IndexOfAny(['0', 'O', 'o', '1', 'l', 'I', 'i']).ShouldBe(-1);
            PoliticaClave.Validar(clave, "jperez").IsSuccess.ShouldBeTrue();
        }
    }

    [Fact]
    public void La_temporal_es_aleatoria()
    {
        Enumerable.Range(0, 100).Select(_ => GeneradorClaveTemporal.Generar()).Distinct().Count().ShouldBe(100);
    }
}
