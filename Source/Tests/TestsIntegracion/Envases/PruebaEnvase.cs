using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>
/// Atajos de los tests de envases. Carga tres tipos de movimiento: Ingreso y Devolución suman stock ('S'),
/// Entrega resta stock ('R'). Con cliente, la Entrega le sube la deuda y la Devolución se la baja.
/// </summary>
public abstract class PruebaEnvase(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string Ingreso = "I";
    protected const string Entrega = "E";
    protected const string Devolucion = "D";

    protected int EnvaseId { get; private set; }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync($"""
            INSERT EnvaseKardexTipoMov(Id, Descripcion, Impacto, CreateUserId) VALUES
                ('{Ingreso}', 'Ingreso', 'S', {Usuario}),
                ('{Entrega}', 'Entrega', 'R', {Usuario}),
                ('{Devolucion}', 'Devolución', 'S', {Usuario});
            """, Ct);
        EnvaseId = await CrearEnvaseAsync("B20", "Bidón 20 L");
    }

    protected async Task<int> CrearEnvaseAsync(string codigo, string descripcion) =>
        (await Api.PostAsync("MIGASOFT/envases", new { userId = Usuario, codigo, descripcion }, Ct)).Debe(HttpStatusCode.Created).Id;

    /// <summary>Un movimiento del lote. Sin cliente es un ajuste: no toca saldos de clientes.</summary>
    protected object Movimiento(string tipo, int cantidad, int? clienteId = null, int? envaseId = null, DateTime? fecha = null) => new
    {
        clienteId,
        envaseId = envaseId ?? EnvaseId,
        sucursalId = Catalogos.SucursalId,
        tipoMovimientoId = tipo,
        fechaMovimiento = fecha ?? DateTime.Today.AddDays(-1),
        cantidad,
        observaciones = "test"
    };

    protected Task<RespuestaApi> RegistrarAsync(params object[] movimientos) =>
        Api.PostAsync("MIGASOFT/envases/movimientos", new { userId = Usuario, movimientos }, Ct);

    /// <summary>Stock del envase en la sucursal de prueba; -1 si todavía no hay fila de stock.</summary>
    protected Task<int> StockAsync() => Api.EscalarAsync<int>(
        $"SELECT COALESCE((SELECT Stock FROM EnvaseStock WHERE EnvaseId = {EnvaseId} AND SucursalId = {Catalogos.SucursalId}), -1)", Ct);

    /// <summary>Envases que el cliente adeuda; -1 si todavía no tiene fila de saldo.</summary>
    protected Task<int> SaldoAsync(int clienteId) => Api.EscalarAsync<int>(
        $"SELECT COALESCE((SELECT CantidadPrestada FROM ClienteEnvaseSaldo WHERE ClienteId = {clienteId} AND EnvaseId = {EnvaseId}), -1)", Ct);

    protected Task<int> MovimientosGuardadosAsync() => Api.EscalarAsync<int>("SELECT COUNT(*) FROM EnvaseKardex", Ct);
}
