using BizArticulos.Interfaces;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using BizFacturacion.Commands;
using BizFacturacion.Domain;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;
using BizFacturacion.UseCases;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;
using BizListaPrecio.UseCases;
using NSubstitute;
using TestsUnidad.Core;

namespace TestsUnidad.Facturacion;

/// <summary>
/// Los importes de una venta a cuenta corriente cierran al centavo con cualquier combinación de artículos, alícuotas, descuentos,
/// anticipos, cuotas e intereses. Son ventas al azar con semilla fija: si una falla, se repite siempre igual.
/// </summary>
public class ImportesCuentaCorrienteTests
{
    private const int Ventas = 600;
    private const int ClienteId = 3;
    private const int CuentaId = 55;
    private const int EfectivoId = 1;
    private const int CreditoId = 2;
    private const int Visa = 1;
    private const int PlanPropioId = 8;

    private static readonly (string Tratamiento, int Id, decimal Porcentaje)[] Alicuotas =
        [("G", 5, 21m), ("G", 4, 10.5m), ("G", 6, 27m), ("G", 3, 0m), ("E", 3, 0m), ("N", 3, 0m)];

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pagos_cuotas_renglones_y_totales_cierran_al_centavo()
    {
        var azar = new Random(12345);
        var emitidas = 0;

        for (var i = 0; i < Ventas; i++)
        {
            var caso = NuevoCaso(azar);
            if (caso is null)
                continue;

            var grabado = new Grabado();
            var resultado = await CasoDeUso(caso, grabado).ExecuteAsync(caso.Pedido, _ct);
            if (!resultado.IsSuccess)
            {
                // El único rechazo posible: menos centavos que cuotas.
                resultado.Errors.Select(e => e.Code).ShouldBe(["CCT_CUOTAS_EXCESIVAS"], $"venta {i}");
                continue;
            }

            emitidas++;
            Verificar(caso, grabado, $"venta {i}");
        }

        emitidas.ShouldBeGreaterThan(Ventas * 9 / 10, "casi todas tienen que emitirse: si no, no se probó nada");
    }

    private static void Verificar(Caso caso, Grabado grabado, string venta)
    {
        var (comprobante, renglones, pagos, cuotas) = (grabado.Comprobante!, grabado.Renglones, grabado.Pagos, grabado.Cuotas);
        var financiado = caso.Pedido.CuentaCorriente!;
        var deuda = financiado.Importe + ReglasPago.Interes(financiado.Importe, caso.Planes[PlanPropioId].Coeficiente);

        cuotas.Sum(c => c.Importe).ShouldBe(deuda, venta);
        cuotas.Count.ShouldBe(financiado.CantidadCuotas, venta);
        cuotas.ShouldAllBe(c => c.Importe > 0, venta);
        (pagos.Sum(p => p.Importe) + deuda).ShouldBe(comprobante.Total, venta);

        // El interés, solo en sus renglones: lo que se vendió no cambia por financiarlo.
        renglones.Where(r => r.TipoRenglon == TiposRenglon.Articulo).Sum(r => r.Neto + r.IVA).ShouldBe(caso.TotalSinInteres, venta);
        renglones.Sum(r => r.Neto + r.IVA).ShouldBe(comprobante.Total, venta);
        renglones.Sum(r => r.IVA).ShouldBe(comprobante.IVA, venta);

        // Lo que controlan los CHECK de la base.
        (comprobante.SubTotal - comprobante.Descuento).ShouldBe(comprobante.NetoGravado + comprobante.NoGravado + comprobante.Exento, venta);
        comprobante.Total.ShouldBe(comprobante.NetoGravado + comprobante.NoGravado + comprobante.Exento + comprobante.IVA, venta);
        renglones.ShouldAllBe(r => r.Neto >= 0 && r.IVA >= 0 && r.Descuento >= 0 && r.PrecioUnitario >= 0, venta);
        renglones.ShouldAllBe(r => r.TratamientoIVA == "G" || r.IVA == 0, venta);

        // El mismo pedido es la misma venta, y un centavo más financiado ya es otra.
        var emitida = Emitida(caso, grabado, deuda);
        ReglasFactura.EsLaMisma(emitida, caso.Pedido).ShouldBeTrue(venta);
        ReglasFactura.EsLaMisma(emitida, caso.Pedido with { CuentaCorriente = financiado with { Importe = financiado.Importe + 0.01m } })
            .ShouldBeFalse(venta);
    }

    private static FacturaEmitida Emitida(Caso caso, Grabado grabado, decimal deuda) => new(
        900, caso.Pedido.UserId, caso.Pedido.SucursalId, ClienteId, caso.Pedido.CondicionVentaId, new Receptor(80, "30712345678", "Sur"),
        [.. grabado.Renglones.Where(r => r.ArticuloId is not null).Select(r => new LineaEmitida(r.ArticuloId!.Value, r.Cantidad, r.PrecioUnitario))],
        [.. grabado.Pagos.Select(p => new PagoEmitido(p.TipoMedioPagoId, p.MarcaTarjetaId, p.PlanFinanciacionId, p.NumeroReferencia, p.Importe,
            p.PlanFinanciacionId is { } plan ? caso.Planes[plan].Coeficiente : null))],
        new DeudaEmitida(CuentaId, caso.Pedido.CuentaCorriente!.CantidadCuotas, deuda, caso.Planes[PlanPropioId].Coeficiente));

    /// <summary>null si la venta salió por menos de dos centavos: no hay qué repartir.</summary>
    private static Caso? NuevoCaso(Random azar)
    {
        decimal escala = azar.Next(4) switch { 0 => 1, 1 => 100, 2 => 100_000, _ => 100_000_000 };
        var cantidadLineas = azar.Next(50) == 0 ? 200 : azar.Next(1, 7);
        var articulos = new List<ArticuloVenta>();
        var precios = new Dictionary<int, decimal>();
        var lineas = new List<LineaVenta>();
        for (var id = 1; id <= cantidadLineas; id++)
        {
            var (tratamiento, alicuotaId, porcentaje) = Alicuotas[azar.Next(Alicuotas.Length)];
            articulos.Add(new ArticuloVenta(id, $"A{id}", "Artículo", "UN", true, true, tratamiento, alicuotaId, porcentaje));
            precios[id] = azar.Next(1, 10_000) / 10_000m * escala;
            lineas.Add(new LineaVenta(id, azar.Next(1, 300_000) / 10_000m, null, azar.Next(3) == 0 ? azar.Next(0, 9_999) / 100m : 0));
        }

        var descuento = azar.Next(3) == 0 ? azar.Next(0, 5_000) / 100m : 0;
        var total = CalculadoraFactura.Totalizar(CalculadoraFactura.CalcularArticulos([.. lineas.Zip(articulos, (l, a) =>
            new RenglonVenta(l.Cantidad, precios[a.Id], l.DescuentoPorcentaje, a.TratamientoIVA, a.AlicuotaIVAId, a.AlicuotaIVA))], descuento).Value!).Total;
        if (total < 0.02m)
            return null;

        var cuotas = (short)azar.Next(1, 61);
        var planes = new Dictionary<int, PlanFinanciacion>
        {
            [PlanPropioId] = Plan(PlanPropioId, cuotas, azar.Next(5) == 0 ? 1 : 1 + azar.Next(1, 2_000_000) / 1_000_000m, marca: null)
        };

        // Un cuarto se financia entero; el resto lleva hasta tres anticipos, en efectivo o con tarjeta en cuotas.
        var financiado = azar.Next(4) == 0 ? total : Parte(total, azar);
        var resto = total - financiado;
        var pagos = new List<PagoVenta>();
        while (resto > 0)
        {
            var importe = pagos.Count == 2 || azar.Next(2) == 0 ? resto : Parte(resto, azar);
            resto -= importe;
            if (azar.Next(2) == 0)
            {
                pagos.Add(new PagoVenta(EfectivoId, importe, null, null, null));
                continue;
            }

            var planId = 20 + pagos.Count;
            planes[planId] = Plan(planId, 6, 1 + azar.Next(0, 900_000) / 1_000_000m, Visa);
            pagos.Add(new PagoVenta(CreditoId, importe, Visa, planId, null));
        }

        return new Caso(articulos, precios, descuento, planes, total, new AltaFacturaCommand(7, Guid.NewGuid(), 1, ClienteId, null, 2, null, null,
            lineas, pagos, new VentaCuentaCorriente(CuentaId, financiado, cuotas), PuedeCambiarPrecio: true));
    }

    /// <summary>De un centavo a todo el importe.</summary>
    private static decimal Parte(decimal importe, Random azar) => azar.NextInt64(1, (long)(importe * 100) + 1) / 100m;

    private static PlanFinanciacion Plan(int id, short cuotas, decimal coeficiente, int? marca) => new()
    {
        Id = id, Descripcion = $"Plan {id}", MarcaTarjetaId = marca, CantidadCuotas = cuotas, Coeficiente = coeficiente,
        MesesPrimerVencimiento = 1, MesesEntreVencimientos = 1, Activo = true
    };

    /// <summary>El caso de uso con sus servicios reales. Solo los puertos son falsos, y guardan lo que se iba a grabar.</summary>
    private static AddFacturaUseCase CasoDeUso(Caso caso, Grabado grabado)
    {
        var reloj = new RelojFijo(new DateTimeOffset(2027, 1, 31, 15, 0, 0, TimeSpan.Zero));

        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.ExecuteInTransactionAsync<Result<int>>(default!, default).ReturnsForAnyArgs(
            llamada => llamada.Arg<Func<CancellationToken, Task<Result<int>>>>()(llamada.Arg<CancellationToken>()));

        var referencias = Substitute.For<IReferenciasFactura>();
        referencias.GetSucursalAsync(default, default).ReturnsForAnyArgs(new SucursalVenta(1, null));
        referencias.GetClienteAsync(default, default).ReturnsForAnyArgs(new ClienteVenta(ClienteId, "Sur", "30712345678", 1, "A", false, true));
        referencias.GetMonedaIdAsync(default!, default).ReturnsForAnyArgs(1);
        referencias.GetTipoComprobanteIdAsync(default!, default).ReturnsForAnyArgs(1);
        referencias.GetArticulosAsync(default!, default).ReturnsForAnyArgs(caso.Articulos);

        var condiciones = Substitute.For<ICondicionVentaRepository>();
        condiciones.GetByIdAsync(default, default).ReturnsForAnyArgs(Result<CondicionVenta>.Success(new CondicionVenta
        {
            Id = 2, Codigo = "CUENTA_CORRIENTE", Descripcion = "Cuenta Corriente", RequiereCuentaCorriente = true, Activo = true,
            DescuentoPorcentaje = caso.DescuentoCondicion
        }));
        var medios = Substitute.For<ITipoMedioPagoRepository>();
        medios.GetAllAsync(default).ReturnsForAnyArgs([
            new TipoMedioPago { Id = EfectivoId, Codigo = "EFECTIVO", Descripcion = "Efectivo" },
            new TipoMedioPago { Id = CreditoId, Codigo = "TARJETA_CREDITO", Descripcion = "Crédito", EsTarjeta = true }]);
        var marcas = Substitute.For<IMarcaTarjetaRepository>();
        marcas.GetAllAsync(default, default).ReturnsForAnyArgs([new MarcaTarjeta { Id = Visa, Descripcion = "Visa", Activo = true }]);
        var planes = Substitute.For<IPlanFinanciacionRepository>();
        planes.GetAllAsync(default, default).ReturnsForAnyArgs([.. caso.Planes.Values]);

        var listas = Substitute.For<IListaPrecioRepository>();
        listas.ExisteMonedaAsync(default, default).ReturnsForAnyArgs(true);
        listas.GetPredeterminadaAsync(default, default).ReturnsForAnyArgs(
            new ListaPrecio { Id = 2, Codigo = "GRAL", Descripcion = "General", MonedaId = 1, Activo = true, EsPredeterminada = true });
        var listasCliente = Substitute.For<IClienteListaPrecioRepository>();
        listasCliente.ExisteClienteAsync(default, default).ReturnsForAnyArgs(true);
        listasCliente.GetListasAsync(default, default, default).ReturnsForAnyArgs([]);
        var precios = Substitute.For<IPrecioRepository>();
        precios.GetCodigosArticulosAsync(default!, default).ReturnsForAnyArgs(caso.Articulos.ToDictionary(a => a.Id, a => a.Codigo));
        precios.GetPreciosAsync(default, default!, default).ReturnsForAnyArgs(caso.Precios);

        var documentos = Substitute.For<IDocumentoRepository>();
        documentos.GetObjetoAsync(default!, default).ReturnsForAnyArgs(
            new SecuenciaObjeto { Id = 1, Codigo = "COMPROBANTE", Descripcion = "Comprobante", RequierePuntoVenta = true });
        documentos.GetPuntoVentaCompartidoAsync(default, default).ReturnsForAnyArgs(new PuntoVentaSucursal(1, true));
        documentos.TomarNumeroAsync(default, default!, default).ReturnsForAnyArgs(new NumeroTomado(1, 1));
        documentos.InsertarAsync(default, default!, default).ReturnsForAnyArgs(900);

        var cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
        cuentas.GetDetalleAsync(default, default).ReturnsForAnyArgs(Result<CuentaCorrienteDetalle>.Success(
            new CuentaCorrienteDetalle(CuentaId, ClienteId, "C01", "Sur", "30712345678", 1, "ARS", "Peso", null, null, true, 0m, [1])));
        var cuotas = Substitute.For<ICuotaRepository>();
        cuotas.AddAsync(default, default, default!, default).ReturnsForAnyArgs(llamada =>
        {
            grabado.Cuotas = llamada.Arg<IReadOnlyList<Cuota>>();
            return Task.CompletedTask;
        });
        var comprobantes = Substitute.For<IComprobanteRepository>();
        comprobantes.AddAsync(default, default!, default!, default!, default).ReturnsForAnyArgs(llamada =>
        {
            grabado.Comprobante = llamada.Arg<Comprobante>();
            grabado.Renglones = llamada.Arg<IReadOnlyList<ComprobanteDetalle>>();
            grabado.Pagos = llamada.Arg<IReadOnlyList<ComprobanteMedioPago>>();
            return Result.Success();
        });
        comprobantes.GetPorClaveAsync(default, default).ReturnsForAnyArgs((FacturaEmitida?)null);
        comprobantes.GetDetalleAsync(default, default).ReturnsForAnyArgs(new ComprobanteConsultado(null!, [], [], [], []));

        return new AddFacturaUseCase(unitOfWork, referencias, condiciones, medios, marcas, planes, comprobantes,
            new ResolvedorPrecios(listas, precios, listasCliente), new EmisorDocumentos(documentos, reloj),
            new RegistradorStock(Substitute.For<IStockRepository>()),
            new RegistradorDeuda(cuentas, Substitute.For<IReferenciasCuentaCorriente>(), cuotas), new ParametrosFacturacion(10_000_000m), reloj);
    }

    private sealed record Caso(IReadOnlyList<ArticuloVenta> Articulos, IReadOnlyDictionary<int, decimal> Precios, decimal DescuentoCondicion,
        IReadOnlyDictionary<int, PlanFinanciacion> Planes, decimal TotalSinInteres, AltaFacturaCommand Pedido);

    /// <summary>Lo que el caso de uso mandó a guardar.</summary>
    private sealed class Grabado
    {
        public Comprobante? Comprobante { get; set; }

        public IReadOnlyList<ComprobanteDetalle> Renglones { get; set; } = [];

        public IReadOnlyList<ComprobanteMedioPago> Pagos { get; set; } = [];

        public IReadOnlyList<Cuota> Cuotas { get; set; } = [];
    }
}
