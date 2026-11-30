using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>Atajos de los tests de clientes: armado de los bodies del alta y de la modificación.</summary>
public abstract class PruebaCliente(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string Ruta = "MIGASOFT/clientes";

    protected Task<RespuestaApi> AltaAsync(object cuerpo) => Api.PostAsync(Ruta, cuerpo, Ct);

    protected object Alta(string codigo, string cuitBase, object[] direcciones, object[] contactos,
        object? cuentaCorriente = null, int userId = Usuario, int? categoriaIvaId = null, string? cuit = null) => new
    {
        userId,
        codigo,
        cuit = cuit ?? Cuit.Valido(cuitBase),
        razonSocial = RazonSocial(codigo),
        categoriaIVAId = categoriaIvaId ?? Catalogos.CategoriaIvaId,
        fechaNacimiento = "1990-05-10",
        direcciones,
        contactos,
        cuentaCorriente
    };

    protected object Mail(string valor, int? id = null, bool esPrincipal = false) =>
        new { id, tipoContactoId = Catalogos.TipoContactoMailId, valor, esPrincipal };

    protected object Telefono(string valor, int? id = null, bool esPrincipal = false) =>
        new { id, tipoContactoId = Catalogos.TipoContactoTelefonoId, valor, esPrincipal };

    protected async Task<JsonElement> DetalleAsync(int clienteId) =>
        (await Api.GetAsync($"{Ruta}/{clienteId}", Ct)).Debe(HttpStatusCode.OK).Data;

    /// <summary>PUT con el estado final del cliente. Por defecto repite los datos actuales; se cambia solo lo que se pase.</summary>
    protected Task<RespuestaApi> ModificarAsync(JsonElement detalle, object[] direcciones, object[] contactos,
        string? rowVersion = null, bool sinVersion = false, string? razonSocial = null, string? cuit = null) =>
        Api.PutAsync($"{Ruta}/{detalle.GetProperty("id").GetInt32()}", new
        {
            userId = 2,
            rowVersion = sinVersion ? null : rowVersion ?? detalle.GetProperty("rowVersion").GetString(),
            codigo = detalle.GetProperty("codigo").GetString(),
            cuit = cuit ?? detalle.GetProperty("cuit").GetString(),
            razonSocial = razonSocial ?? detalle.GetProperty("razonSocial").GetString(),
            categoriaIVAId = Catalogos.CategoriaIvaId,
            fechaNacimiento = "1990-05-10",
            activo = true,
            direcciones,
            contactos,
            cuentasCorrientes = Array.Empty<object>()
        }, Ct);

    /// <summary>Las direcciones actuales tal cual, para un PUT que no las cambia.</summary>
    protected object[] DireccionesActuales(JsonElement detalle) =>
        [.. detalle.GetProperty("direcciones").EnumerateArray().Select(d => Direccion(
            d.GetProperty("id").GetInt32(), d.GetProperty("calle").GetString()!,
            d.GetProperty("esPrincipal").GetBoolean(), d.GetProperty("tipoDireccionId").GetInt32()))];

    protected Task<RespuestaApi> BorrarAsync(int clienteId, string? rowVersion, int userId = 3) =>
        Api.DeleteAsync(rowVersion is null
            ? $"{Ruta}/{clienteId}?userId={userId}"
            : $"{Ruta}/{clienteId}?userId={userId}&rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);

    protected Task<int> ClientesGuardadosAsync() => Api.EscalarAsync<int>("SELECT COUNT(*) FROM Cliente", Ct);

    protected static int IdDe(JsonElement detalle, string coleccion, string propiedad, string valor) =>
        detalle.GetProperty(coleccion).EnumerateArray().Single(f => f.GetProperty(propiedad).GetString() == valor).GetProperty("id").GetInt32();
}
