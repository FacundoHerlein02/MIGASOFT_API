using System.Net;
using Microsoft.Data.SqlClient;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Base de todo test de integración: antes de cada test vacía la base y carga los catálogos mínimos,
/// así cada test arranca igual sin importar cuáles corrieron antes, y se puede correr solo.
/// </summary>
public abstract class PruebaIntegracion(ApiFixture api) : IAsyncLifetime
{
    protected const int Usuario = 1;

    protected const int Inexistente = 999999;

    protected ApiFixture Api { get; } = api;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected Catalogos Catalogos { get; private set; } = null!;

    /// <summary>
    /// Quien opera en los tests: el usuario 2, con todos los permisos salvo USUARIOS_ADMINISTRAR, así no cuenta como
    /// administrador (la guardia del último administrador ve el sistema como lo dejó cada test).
    /// </summary>
    protected const int Operador = 2;

    private string? _tokenOperador;

    /// <summary>Una clase de tests que necesita más datos de partida la extiende, llamando primero a base.InitializeAsync().</summary>
    public virtual async ValueTask InitializeAsync()
    {
        await Api.LimpiarAsync(Ct);
        Catalogos = await Catalogos.SembrarAsync(Api, Ct);
        Api.TokenPorDefecto = TokenOperadorAsync;
    }

    /// <summary>
    /// El token del operador. La limpieza borra sus permisos individuales y sus sesiones, así que se le dan otra vez en
    /// el primer pedido de cada test (no antes: un test que no usa la API no los ve).
    /// </summary>
    protected async Task<string> TokenOperadorAsync()
    {
        if (_tokenOperador is not null)
            return _tokenOperador;

        await Api.EjecutarSqlAsync($"""
            INSERT UsuarioPermiso(UsuarioId, PermisoId, Permitido, CreateUserId)
            SELECT {Operador}, Id, 1, {Usuario} FROM Permiso WHERE IsDeleted = 0 AND Codigo <> 'USUARIOS_ADMINISTRAR';
            """, Ct);
        return _tokenOperador = await Api.EmitirTokenAsync(Operador, Ct);
    }

    /// <summary>Una clase que modifica tablas sembradas (Respawn no las limpia) la extiende para dejarlas como estaban.</summary>
    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Para tablas sembradas, que Respawn no limpia: lo que el test agrega se borra antes (por si una corrida
    /// anterior se cortó) y después, aunque la prueba falle.
    /// </summary>
    protected async Task ConFilasTemporalesAsync(string insertar, string borrar, Func<Task> prueba)
    {
        await Api.EjecutarSqlAsync(borrar, Ct);
        await Api.EjecutarSqlAsync(insertar, Ct);
        try
        {
            await prueba();
        }
        finally
        {
            await Api.EjecutarSqlAsync(borrar, CancellationToken.None);
        }
    }

    /// <summary>Pide un alta mientras otra igual (el insert) está sin confirmar: la validación no la ve y la frena el índice único.</summary>
    protected async Task ChocarConUnAltaEnCursoAsync(string insert, string ruta, object cuerpo, string error)
    {
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await using (var comando = new SqlCommand(insert, conexion, enCurso))
            await comando.ExecuteNonQueryAsync(Ct);

        // Pasó la validación y espera en el índice único: si no esperara, el test no estaría probando el choque.
        var alta = Api.PostAsync(ruta, cuerpo, Ct);
        (await Task.WhenAny(alta, Task.Delay(TimeSpan.FromSeconds(2), Ct))).ShouldNotBe(alta);
        await enCurso.CommitAsync(Ct);

        (await alta.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Conflict, error);
    }

    /// <summary>Alta de un cliente por la API, con una dirección fiscal principal. Devuelve su Id.</summary>
    protected async Task<int> CrearClienteAsync(string codigo, string cuitBase)
    {
        var respuesta = await Api.PostAsync("MIGASOFT/clientes", new
        {
            codigo,
            cuit = Cuit.Valido(cuitBase),
            razonSocial = RazonSocial(codigo),
            categoriaIVAId = Catalogos.CategoriaIvaId,
            fechaNacimiento = "1990-05-10",
            direcciones = new[] { Direccion(id: null, calle: "Calle " + codigo) },
            contactos = Array.Empty<object>()
        }, Ct);

        return respuesta.Debe(HttpStatusCode.Created).Id;
    }

    /// <summary>La versión guardada de una fila, como la devuelve el GET. De un Id inexistente, una cualquiera.</summary>
    protected async Task<string> VersionAsync(string tabla, int id) => Convert.ToBase64String(await Api.EscalarAsync<byte[]>(
        $"SELECT ISNULL((SELECT CAST(RowVersion AS binary(8)) FROM {tabla} WHERE Id = {id}), CAST(1 AS binary(8)))", Ct));

    protected async Task BorrarClienteEnLaBaseAsync(int clienteId) =>
        await Api.EjecutarSqlAsync($"UPDATE Cliente SET IsDeleted = 1, DeletedUserId = {Usuario}, DeletedDateUtc = SYSUTCDATETIME() WHERE Id = {clienteId}", Ct);

    protected static string RazonSocial(string codigo) => $"Cliente {codigo}";

    protected object Direccion(int? id, string calle, bool esPrincipal = true, int? tipoDireccionId = null) => new
    {
        id,
        tipoDireccionId = tipoDireccionId ?? Catalogos.TipoDireccionId,
        calle,
        numero = "123",
        codigoPostal = "1000",
        localidadId = Catalogos.LocalidadId,
        esPrincipal
    };

    /// <summary>
    /// Deja la cuenta corriente con deuda: un comprobante vigente con una cuota sin imputar. Arma con datos reales toda la
    /// cadena que exigen las FK (serie, tipo, documento); la sucursal es la de los catálogos.
    /// Es una factura B del punto de venta 1: la serie fiscal es global, sin sucursal ni prefijo.
    /// </summary>
    protected async Task AgregarDeudaAsync(int cuentaId, int clienteId, int monedaId) =>
        await Api.EjecutarSqlAsync($"""
            DECLARE @tipo int, @serie int, @documento int;
            SELECT @tipo = Id FROM TipoComprobante WHERE Codigo = 'FACTB';
            INSERT SecuenciaNumerica(ObjetoId, TipoComprobanteId, PuntoVenta, CreateUserId)
            SELECT Id, @tipo, 1, {Usuario} FROM SecuenciaObjeto WHERE Codigo = 'COMPROBANTE';
            SET @serie = SCOPE_IDENTITY();
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, PuntoVenta, Numero, Fecha, CreateUserId)
            VALUES (@tipo, @serie, {Catalogos.SucursalId}, 1, 1, '2026-11-01', {Usuario});
            SET @documento = SCOPE_IDENTITY();
            INSERT Comprobante(Id, ClienteId, ClienteCuentaCorrienteId, MonedaId, CondicionVentaId, Total)
            VALUES (@documento, {clienteId}, {cuentaId}, {monedaId}, (SELECT TOP 1 Id FROM CondicionVenta ORDER BY Id), 100);
            INSERT ComprobanteVencimiento(ComprobanteId, NumeroCuota, FechaVencimiento, Importe, CreateUserId)
            VALUES (@documento, 1, '2026-12-01', 100, {Usuario});
            """, Ct);

    /// <summary>
    /// Anula los comprobantes de la cuenta. La anulación es de la cabecera (Documento), no del Comprobante:
    /// un comprobante anulado no cuenta como deuda aunque sus cuotas sigan sin imputar.
    /// </summary>
    protected async Task AnularDeudaAsync(int cuentaId) =>
        await Api.EjecutarSqlAsync($"""
            UPDATE Documento
            SET Anulado = 1, MotivoAnulacion = 'Prueba', AnuladoUserId = {Usuario}, AnuladoDateUtc = SYSUTCDATETIME()
            WHERE Id IN (SELECT Id FROM Comprobante WHERE ClienteCuentaCorrienteId = {cuentaId});
            """, Ct);

    /// <summary>
    /// Cancela toda la deuda de la cuenta con un recibo a nombre de quien paga (puede ser el titular pagando lo de un
    /// autorizado), imputado por el total a cada cuota. Usa la serie que armó AgregarDeudaAsync.
    /// </summary>
    protected async Task PagarDeudaAsync(int cuentaId, int clienteQuePagaId) =>
        await Api.EjecutarSqlAsync($"""
            DECLARE @recibo int;
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, PuntoVenta, Numero, Fecha, CreateUserId)
            SELECT TOP 1 d.TipoComprobanteId, d.SecuenciaNumericaId, d.SucursalId, d.PuntoVenta,
                   (SELECT MAX(Numero) + 1 FROM Documento), '2026-11-15', {Usuario}
            FROM Documento d JOIN Comprobante c ON c.Id = d.Id
            WHERE c.ClienteCuentaCorrienteId = {cuentaId};
            SET @recibo = SCOPE_IDENTITY();
            INSERT Comprobante(Id, ClienteId, ClienteCuentaCorrienteId, MonedaId, CondicionVentaId, Total)
            SELECT TOP 1 @recibo, {clienteQuePagaId}, ClienteCuentaCorrienteId, MonedaId, CondicionVentaId, 100
            FROM Comprobante WHERE ClienteCuentaCorrienteId = {cuentaId};
            INSERT Imputacion(ComprobanteVencimientoId, ComprobanteOrigenId, FechaImputacion, Importe, CreateUserId)
            SELECT v.Id, @recibo, '2026-11-15', v.Importe, {Usuario}
            FROM ComprobanteVencimiento v JOIN Comprobante c ON c.Id = v.ComprobanteId
            WHERE c.ClienteCuentaCorrienteId = {cuentaId};
            """, Ct);
}
