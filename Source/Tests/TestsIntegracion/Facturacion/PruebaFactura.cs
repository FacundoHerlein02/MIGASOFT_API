using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;
using TestsIntegracion.ListasPrecio;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// Atajos para emitir facturas por la API. Cada test arranca con el punto de venta 1 en la sucursal, un cliente responsable
/// inscripto, 100 kg de pan a $10.000 (sin IVA) y un plan de 3 cuotas de Visa con 15 % de interés.
/// </summary>
public abstract class PruebaFactura(ApiFixture api) : PruebaListaPrecio(api)
{
    protected const string RutaFacturas = "MIGASOFT/facturas";
    protected const string RutaComprobantes = "MIGASOFT/comprobantes";
    protected const HttpStatusCode ReglaDeNegocio = HttpStatusCode.UnprocessableEntity;
    protected const int Visa = 1;

    protected int Contado { get; private set; }

    protected int Tarjeta { get; private set; }

    protected int CuentaCorriente { get; private set; }

    protected int EfectivoId { get; private set; }

    protected int CreditoId { get; private set; }

    protected int ClienteId { get; private set; }

    protected int ListaId { get; private set; }

    protected int PanId { get; private set; }

    protected int Plan3Id { get; private set; }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync(PruebaFinanciacion.Restaurar, Ct);

        Contado = await Api.EscalarAsync<int>("SELECT Id FROM CondicionVenta WHERE Codigo = 'CONTADO'", Ct);
        Tarjeta = await Api.EscalarAsync<int>("SELECT Id FROM CondicionVenta WHERE Codigo = 'TARJETA'", Ct);
        CuentaCorriente = await Api.EscalarAsync<int>("SELECT Id FROM CondicionVenta WHERE Codigo = 'CUENTA_CORRIENTE'", Ct);
        EfectivoId = await MedioAsync("EFECTIVO");
        CreditoId = await MedioAsync("TARJETA_CREDITO");
        await UsarPuntoVentaAsync(1, Catalogos.SucursalId);

        ClienteId = await CrearClienteAsync("C01", "3071234567");
        ListaId = await CrearListaAsync("GRAL", predeterminada: true);
        PanId = await CrearArticuloAsync("PAN01");
        await CargarPrecioAsync(ListaId, PanId, 10_000m);
        await CargarStockAsync(PanId, 100m);
        Plan3Id = (await Api.PostAsync("MIGASOFT/planes-financiacion", new
        {
            descripcion = "Visa 3 cuotas", marcaTarjetaId = Visa, cantidadCuotas = 3, coeficiente = 1.15m
        }, Ct)).Debe(HttpStatusCode.Created).Id;
    }

    public override async ValueTask DisposeAsync()
    {
        // Un comprobante que use un plan de prueba no dejaría borrarlo.
        await Api.LimpiarAsync(CancellationToken.None);
        await Api.EjecutarSqlAsync(PruebaFinanciacion.Restaurar, CancellationToken.None);
        await base.DisposeAsync();
    }

    protected Task<int> MedioAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM TipoMedioPago WHERE Codigo = '{codigo}'", Ct);

    protected Task UsarPuntoVentaAsync(short numero, int sucursalId) => Api.EjecutarSqlAsync($"""
        INSERT PuntoVenta(Numero, Descripcion, CreateUserId) VALUES ({numero}, 'Punto {numero}', {Usuario});
        UPDATE Sucursal SET PuntoVentaId = SCOPE_IDENTITY() WHERE Id = {sucursalId};
        """, Ct);

    protected Task DescuentoContadoAsync(int porcentaje) =>
        Api.EjecutarSqlAsync($"UPDATE CondicionVenta SET DescuentoPorcentaje = {porcentaje} WHERE Id = {Contado}", Ct);

    /// <summary>Un cliente fijo para vender sin datos, marcado por la API y asignado a la sucursal.</summary>
    protected async Task<int> CrearConsumidorFinalAsync(string codigo = "CF", int? sucursal = null)
    {
        var id = await AltaConsumidorFinalAsync(codigo);
        await AsignarConsumidorFinalAsync(id, sucursal ?? Catalogos.SucursalId);
        return id;
    }

    protected Task AsignarConsumidorFinalAsync(int clienteId, int sucursalId) =>
        Api.EjecutarSqlAsync($"UPDATE Sucursal SET ClienteConsumidorFinalId = {clienteId} WHERE Id = {sucursalId}", Ct);

    private async Task<int> AltaConsumidorFinalAsync(string codigo) => (await Api.PostAsync("MIGASOFT/clientes", new
    {
        codigo,
        cuit = Cuit.Valido("3099999999"),
        razonSocial = "Consumidor Final",
        categoriaIVAId = await Api.EscalarAsync<int>("SELECT Id FROM CategoriaIVA WHERE Codigo = 'CF'", Ct),
        esConsumidorFinal = true,
        fechaNacimiento = "1990-05-10",
        direcciones = new[] { Direccion(id: null, calle: "Mostrador") },
        contactos = Array.Empty<object>()
    }, Ct)).Debe(HttpStatusCode.Created).Id;

    protected static object Vende(int articuloId, decimal cantidad = 1, decimal? precioUnitario = null, decimal descuentoPorcentaje = 0) =>
        new { articuloId, cantidad, precioUnitario, descuentoPorcentaje };

    protected object Efectivo(decimal importe) => new { tipoMedioPagoId = EfectivoId, importe };

    protected object Credito(decimal importe, int? plan, int? marca = Visa) => new
    {
        tipoMedioPagoId = CreditoId, importe, marcaTarjetaId = marca, planFinanciacionId = plan, numeroReferencia = " 0001 "
    };

    protected object Venta(object[] lineas, object[] pagos, int? condicion = null, int? cliente = null, Guid? clave = null,
        object? receptor = null, int? sucursal = null, int? lista = null, bool sinCliente = false,
        object? cuentaCorriente = null) => new
    {
        claveEmision = clave ?? Guid.NewGuid(),
        sucursalId = sucursal ?? Catalogos.SucursalId,
        clienteId = sinCliente ? (int?)null : cliente ?? ClienteId,
        listaPrecioId = lista,
        condicionVentaId = condicion ?? Contado,
        observaciones = "Entrega a la tarde",
        receptor,
        lineas,
        pagos,
        cuentaCorriente
    };

    protected Task<RespuestaApi> EmitirAsync(object venta, string? token = null) => Api.PostAsync(RutaFacturas, venta, Ct, token);

    /// <summary>Emite un pan de $12.100 con IVA en efectivo, o la venta que se pase.</summary>
    protected async Task<JsonElement> EmitidaAsync(object? venta = null) =>
        (await EmitirAsync(venta ?? Venta([Vende(PanId)], [Efectivo(12_100m)]))).Debe(HttpStatusCode.Created).Data;

    protected static decimal Importe(JsonElement objeto, string campo) => objeto.GetProperty(campo).GetDecimal();

    protected static string? Texto(JsonElement objeto, string campo) => objeto.GetProperty(campo).GetString();

    /// <summary>Que no haya quedado nada de una venta rechazada: ni documento, ni comprobante, ni kardex, ni stock movido.</summary>
    protected async Task NadaEmitidoAsync(int documentosPrevios = 0)
    {
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(documentosPrevios);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Comprobante", Ct)).ShouldBe(documentosPrevios);
        (await Api.EscalarAsync<long>("SELECT ISNULL(SUM(UltimoNumero), 0) FROM SecuenciaNumerica", Ct)).ShouldBe(documentosPrevios);
        (await StockAsync(PanId)).ShouldBe(100m - documentosPrevios);
    }
}
