using System.Net;
using System.Text.Json.Nodes;
using TestsIntegracion.Infraestructura;
using TestsIntegracion.Seguridad;

namespace TestsIntegracion.Contrato;

/// <summary>
/// El JSON admite null dentro de una lista. En cualquier lote, una fila nula es un error de quien llama: 400 con la fila
/// señalada, nunca un 500. El resto del cuerpo es válido, así el único error posible es ese.
/// Que ningún request nuevo se olvide de la regla lo exige TestsArquitectura/FilasNulasTests.
/// </summary>
public class FilasNulasTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string Version = "\"rowVersion\": \"AAAAAAAAB9E=\"";

    private const string Articulo =
        "\"codigo\": \"PAN\", \"descripcion\": \"Pan\", \"articuloTipoId\": \"P\", \"unidadMedidaId\": 1, \"alicuotaIVAId\": 1";

    private const string UsuarioNuevo = "\"nombreUsuario\": \"ANA.PEREZ\", \"nombre\": \"Ana\", \"apellido\": \"Pérez\", \"grupoIds\": []";

    private const string Direcciones =
        "\"direcciones\": [{ \"tipoDireccionId\": 1, \"calle\": \"Mitre\", \"numero\": \"1\", \"codigoPostal\": \"1000\", \"localidadId\": 1, \"esPrincipal\": true }]";

    private static readonly string Cliente =
        $"\"codigo\": \"C1\", \"cuit\": \"{Cuit.Valido("2012345678")}\", \"razonSocial\": \"Uno\", \"categoriaIVAId\": 1, \"fechaNacimiento\": \"1990-05-10\"";

    /// <summary>Método, ruta, lista que lleva la fila nula y el resto del cuerpo.</summary>
    public static TheoryData<string, string, string, string> Lotes => new()
    {
        { "POST", "movimientos-stock", "Lineas", "\"tipoComprobanteId\": 1, \"sucursalId\": 1" },
        { "POST", "transferencias-stock", "Lineas", "\"sucursalOrigenId\": 1, \"sucursalDestinoId\": 2" },
        { "POST", "articulos", "Codigos", Articulo },
        { "PUT", "articulos/1", "Codigos", $"{Version}, {Articulo}" },
        { "POST", "envases/movimientos", "Movimientos", "" },
        { "POST", "clientes", "Direcciones", Cliente },
        { "POST", "clientes", "Contactos", $"{Cliente}, {Direcciones}" },
        { "PUT", "clientes/1", "Direcciones", $"{Version}, {Cliente}" },
        { "PUT", "clientes/1", "Contactos", $"{Version}, {Cliente}, {Direcciones}" },
        { "PUT", "clientes/1", "CuentasCorrientes", $"{Version}, {Cliente}, {Direcciones}" },
        { "POST", "usuarios", "Excepciones", UsuarioNuevo },
        { "PUT", "usuarios/1", "Excepciones", $"{Version}, {UsuarioNuevo}" },
        { "POST", "listas-precio/1/precios", "Precios", "" },
        { "PUT", "listas-precio/1/precios", "Precios", "" }
    };

    [Theory]
    [MemberData(nameof(Lotes))]
    public async Task Una_fila_nula_devuelve_400_y_dice_cual_es(string metodo, string ruta, string lista, string resto)
    {
        var separador = resto.Length == 0 ? "" : ", ";
        var cuerpo = JsonNode.Parse($"{{ {resto}{separador}\"{lista}\": [null] }}")!;

        var respuesta = metodo == "POST"
            ? await Api.PostAsync($"MIGASOFT/{ruta}", cuerpo, Ct)
            : await Api.PutAsync($"MIGASOFT/{ruta}", cuerpo, Ct);

        respuesta.Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        respuesta.Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe($"{lista}[0]");
    }
}
