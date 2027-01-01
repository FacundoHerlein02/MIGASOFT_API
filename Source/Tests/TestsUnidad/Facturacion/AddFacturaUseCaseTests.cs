using BizArticulos.Interfaces;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.UseCases;
using BizDocumentos.Interfaces;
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
/// Ramas de la emisión que no hace falta probar contra la base: el permiso de precios, la clave de emisión y que nada se
/// escriba si algo está mal. La emisión completa, con números y stock reales, está en TestsIntegracion/Facturacion.
/// </summary>
public class AddFacturaUseCaseTests
{
    private const int Actor = 7;
    private const int Contado = 1;
    private const int CuentaCorriente = 2;
    private const int Efectivo = 1;
    private const int Pan = 10;
    private static readonly Guid Clave = Guid.NewGuid();
    private static readonly DateTimeOffset Ahora = new(2026, 12, 31, 15, 0, 0, TimeSpan.Zero);

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IReferenciasFactura _referencias = Substitute.For<IReferenciasFactura>();
    private readonly ICondicionVentaRepository _condiciones = Substitute.For<ICondicionVentaRepository>();
    private readonly ITipoMedioPagoRepository _medios = Substitute.For<ITipoMedioPagoRepository>();
    private readonly IMarcaTarjetaRepository _marcas = Substitute.For<IMarcaTarjetaRepository>();
    private readonly IPlanFinanciacionRepository _planes = Substitute.For<IPlanFinanciacionRepository>();
    private readonly IComprobanteRepository _comprobantes = Substitute.For<IComprobanteRepository>();
    private readonly IListaPrecioRepository _listas = Substitute.For<IListaPrecioRepository>();
    private readonly IPrecioRepository _precios = Substitute.For<IPrecioRepository>();
    private readonly IClienteListaPrecioRepository _listasCliente = Substitute.For<IClienteListaPrecioRepository>();
    private readonly AddFacturaUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AddFacturaUseCaseTests()
    {
        var reloj = new RelojFijo(Ahora);
        _casoDeUso = new AddFacturaUseCase(_unitOfWork, _referencias, _condiciones, _medios, _marcas, _planes, _comprobantes,
            new ResolvedorPrecios(_listas, _precios, _listasCliente),
            new EmisorDocumentos(Substitute.For<IDocumentoRepository>(), reloj), new RegistradorStock(Substitute.For<IStockRepository>()),
            new RegistradorDeuda(Substitute.For<IClienteCuentaCorrienteRepository>(), Substitute.For<IReferenciasCuentaCorriente>(), Substitute.For<ICuotaRepository>()),
            new ParametrosFacturacion(10_000_000m), reloj);

        // Una venta que sale bien: un pan de $100 + IVA en efectivo.
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns(new SucursalVenta(1, null));
        _referencias.GetClienteAsync(3, Arg.Any<CancellationToken>()).Returns(new ClienteVenta(3, "Sur", "30712345678", 1, "A", false, true));
        _referencias.GetMonedaIdAsync("ARS", Arg.Any<CancellationToken>()).Returns(1);
        _referencias.GetTipoComprobanteIdAsync("FACTA", Arg.Any<CancellationToken>()).Returns(1);
        _referencias.GetTipoComprobanteIdAsync("FACTB", Arg.Any<CancellationToken>()).Returns(2);
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new ArticuloVenta(Pan, "PAN01", "Pan", "KG", true, true, "G", 5, 21m)]);
        _condiciones.GetByIdAsync(Contado, Arg.Any<CancellationToken>()).Returns(Result<CondicionVenta>.Success(
            new CondicionVenta { Id = Contado, Codigo = "CONTADO", Descripcion = "Contado", Activo = true }));
        _condiciones.GetByIdAsync(CuentaCorriente, Arg.Any<CancellationToken>()).Returns(Result<CondicionVenta>.Success(new CondicionVenta
        {
            Id = CuentaCorriente, Codigo = "CUENTA_CORRIENTE", Descripcion = "Cuenta Corriente", RequiereCuentaCorriente = true, Activo = true
        }));
        _medios.GetAllAsync(Arg.Any<CancellationToken>()).Returns([new TipoMedioPago { Id = Efectivo, Codigo = "EFECTIVO", Descripcion = "Efectivo" }]);
        _marcas.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([]);
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([]);
        _listasCliente.ExisteClienteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _listasCliente.GetListasAsync(Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([]);
        _listas.ExisteMonedaAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        _listas.GetPredeterminadaAsync(1, Arg.Any<CancellationToken>()).Returns(new ListaPrecio
        {
            Id = 2, Codigo = "GRAL", Descripcion = "General", MonedaId = 1, Activo = true, EsPredeterminada = true
        });
        _precios.GetCodigosArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, string> { [Pan] = "PAN01" });
        _precios.GetPreciosAsync(Arg.Any<int>(), Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, decimal> { [Pan] = 100m });
        _comprobantes.GetPorClaveAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((FacturaEmitida?)null);
        _comprobantes.GetDetalleAsync(900, Arg.Any<CancellationToken>()).Returns(Detalle(900));
        TransaccionDevuelve(Result<int>.Success(900));
    }

    private void TransaccionDevuelve(Result<int> resultado) =>
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<int>>>>(), Arg.Any<CancellationToken>()).Returns(resultado);

    private static ComprobanteConsultado Detalle(int id) => new(new CabeceraComprobante
    {
        Id = id, TipoCodigo = "FACTA", TipoDescripcion = "", Letra = "A", PuntoVenta = 1, Numero = 1, Fecha = new DateOnly(2026, 12, 31),
        SucursalId = 1, Sucursal = "", ClienteId = 3, Cliente = "", ReceptorDocTipo = 80, ReceptorDocNro = "", ReceptorNombre = "", ReceptorCategoriaIVA = "",
        CondicionVentaId = Contado, CondicionVenta = "", CuentaCorrienteId = null, Titular = null, PlanPropio = null, Moneda = "ARS", Cotizacion = 1, Observaciones = null, DocumentoOrigenId = null,
        SubTotal = 100, Descuento = 0, NetoGravado = 100, NoGravado = 0, Exento = 0, IVA = 21, OtrosTributos = 0, Total = 121
    }, [], [], [], []);

    private static AltaFacturaCommand Venta(decimal? precio = null, decimal descuento = 0, decimal pago = 121m, bool permiso = false,
        int? cliente = 3, int usuario = Actor) =>
        new(usuario, Clave, 1, cliente, null, Contado, null, null, [new LineaVenta(Pan, 1, precio, descuento)],
            [new PagoVenta(Efectivo, pago, null, null, null)], null, permiso);

    /// <summary>La misma venta de $121, toda financiada en la cuenta 55.</summary>
    private static AltaFacturaCommand VentaFinanciada(short cuotas = 3, decimal importe = 121m) =>
        Venta() with { CondicionVentaId = CuentaCorriente, Pagos = [], CuentaCorriente = new VentaCuentaCorriente(55, importe, cuotas) };

    private static PlanFinanciacion Plan(short cuotas, int? marca = null) => new()
    {
        Id = 8, Descripcion = "Plan", MarcaTarjetaId = marca, CantidadCuotas = cuotas, Coeficiente = 1.10m,
        MesesPrimerVencimiento = 1, MesesEntreVencimientos = 1, Activo = true
    };

    private static FacturaEmitida Emitida(decimal cantidad = 1) =>
        new(900, Actor, 1, 3, Contado, new Receptor(80, "30712345678", "Sur"), [new LineaEmitida(Pan, cantidad, 100m)],
            [new PagoEmitido(Efectivo, null, null, null, 121m, null)], null);

    private async Task<string[]> CodigosAsync(AltaFacturaCommand venta) =>
        [.. (await _casoDeUso.ExecuteAsync(venta, _ct)).Errors.Select(e => e.Code)];

    [Fact]
    public async Task Una_venta_valida_se_emite_y_devuelve_el_comprobante()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Venta(), _ct);

        resultado.Value!.Cabecera.Id.ShouldBe(900);
        _unitOfWork.ReceivedCalls().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Sin_usuario_no_consulta_nada()
    {
        (await CodigosAsync(Venta(usuario: 0))).ShouldBe([Errors.Generales.UsuarioRequerido.Code]);
        _comprobantes.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(99.99, 0)]
    [InlineData(150.0, 0)]
    [InlineData(null, 0.01)]
    public async Task Cambiar_el_precio_o_dar_un_descuento_sin_permiso_se_rechaza(double? precio, double descuento)
    {
        (await CodigosAsync(Venta((decimal?)precio, (decimal)descuento))).ShouldBe(["FAC_CAMBIO_PRECIO_SIN_PERMISO"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Mandar_el_mismo_precio_de_la_lista_no_necesita_permiso_y_con_permiso_se_cambia()
    {
        (await CodigosAsync(Venta(precio: 100m))).ShouldBeEmpty();
        (await CodigosAsync(Venta(precio: 50m, pago: 60.50m, permiso: true))).ShouldBeEmpty();
    }

    [Fact]
    public async Task Los_errores_independientes_se_devuelven_juntos_y_no_se_emite()
    {
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns((SucursalVenta?)null);
        _referencias.GetClienteAsync(3, Arg.Any<CancellationToken>()).Returns(new ClienteVenta(3, "Sur", "30712345678", 1, "A", false, Activo: false));
        _medios.GetAllAsync(Arg.Any<CancellationToken>()).Returns([]);
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new ArticuloVenta(Pan, "PAN01", "Pan", "KG", true, Activo: false, "G", 5, 21m)]);

        (await CodigosAsync(Venta())).ShouldBe(
            ["FAC_REFERENCIA_INEXISTENTE", "FAC_CLIENTE_INACTIVO", "FAC_REFERENCIA_INEXISTENTE", "ART_ARTICULO_INACTIVO"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>La sucursal 1 tiene asignado el consumidor final 30; el 31 es de otra.</summary>
    [Theory]
    [InlineData(30, null, null)]
    [InlineData(30, 30, null)]
    [InlineData(30, 31, "FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE")]
    [InlineData(null, 31, "FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE")]
    [InlineData(null, null, "FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL")]
    public async Task Sin_cliente_va_al_consumidor_final_de_la_sucursal_y_el_de_otra_se_rechaza(int? asignado, int? elegido, string? error)
    {
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns(new SucursalVenta(1, asignado));
        foreach (var id in new[] { 30, 31 })
            _referencias.GetClienteAsync(id, Arg.Any<CancellationToken>()).Returns(new ClienteVenta(id, "CF", "30999999995", 4, "B", true, true));

        (await CodigosAsync(Venta(cliente: elegido))).ShouldBe(error is null ? [] : [error]);

        _unitOfWork.ReceivedCalls().Count().ShouldBe(error is null ? 1 : 0);
        await _referencias.Received(error is null ? 1 : 0).GetTipoComprobanteIdAsync("FACTB", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_cliente_no_se_le_factura_a_uno_que_ya_no_es_consumidor_final()
    {
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns(new SucursalVenta(1, 3));

        (await CodigosAsync(Venta(cliente: null))).ShouldBe(["FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Sin_cliente_en_una_sucursal_inexistente_el_unico_error_es_la_sucursal()
    {
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns((SucursalVenta?)null);

        (await CodigosAsync(Venta(cliente: null))).ShouldBe(["FAC_REFERENCIA_INEXISTENTE"]);
    }

    [Fact]
    public async Task Repetir_el_pedido_devuelve_la_factura_emitida_sin_validar_otra_vez()
    {
        _comprobantes.GetPorClaveAsync(Clave, Arg.Any<CancellationToken>()).Returns(Emitida());

        (await _casoDeUso.ExecuteAsync(Venta(), _ct)).Value!.Cabecera.Id.ShouldBe(900);
        _referencias.ReceivedCalls().ShouldBeEmpty();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task La_misma_clave_en_otra_venta_se_rechaza()
    {
        _comprobantes.GetPorClaveAsync(Clave, Arg.Any<CancellationToken>()).Returns(Emitida(cantidad: 2));

        (await CodigosAsync(Venta())).ShouldBe(["FAC_CLAVE_EMISION_EN_USO"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>Al que perdió también pudo frenarlo lo que consumió el otro, por ejemplo el límite de crédito.</summary>
    [Theory]
    [InlineData(1, true, false)]
    [InlineData(2, false, false)]
    [InlineData(1, true, true)]
    public async Task Si_pierde_la_carrera_por_la_clave_responde_con_la_factura_que_gano(int cantidadGanadora, bool esLaMisma, bool porElLimite)
    {
        _comprobantes.GetPorClaveAsync(Clave, Arg.Any<CancellationToken>()).Returns(null, Emitida(cantidadGanadora));
        TransaccionDevuelve(Result<int>.Failure(
            porElLimite ? Errors.CuentasCorrientes.LimiteSuperado(1m, 0m) : Errors.Facturacion.ClaveEmisionEnUso));

        var resultado = await _casoDeUso.ExecuteAsync(Venta(), _ct);

        resultado.IsSuccess.ShouldBe(esLaMisma);
        resultado.Errors.Select(e => e.Code).ShouldBe(esLaMisma ? [] : ["FAC_CLAVE_EMISION_EN_USO"]);
    }

    [Fact]
    public async Task Un_error_al_emitir_se_devuelve_si_nadie_uso_la_clave()
    {
        TransaccionDevuelve(Result<int>.Failure(Errors.CuentasCorrientes.CompradorNoAutorizado));

        (await CodigosAsync(Venta())).ShouldBe(["CCT_COMPRADOR_NO_AUTORIZADO"]);
    }

    [Theory]
    [InlineData(3, null, null)]
    [InlineData(6, null, "FAC_PLAN_PROPIO_INEXISTENTE")]
    [InlineData(3, 1, "FAC_PLAN_PROPIO_INEXISTENTE")]
    public async Task A_cuenta_corriente_usa_el_plan_propio_de_esas_cuotas_y_nunca_el_de_una_tarjeta(int cuotasDelPlan, int? marca, string? error)
    {
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([Plan((short)cuotasDelPlan, marca)]);

        (await CodigosAsync(VentaFinanciada(cuotas: 3))).ShouldBe(error is null ? [] : [error]);
        _unitOfWork.ReceivedCalls().Count().ShouldBe(error is null ? 1 : 0);
    }

    [Fact]
    public async Task La_condicion_y_los_datos_de_la_cuenta_van_juntos_o_ninguno()
    {
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([Plan(3)]);

        (await CodigosAsync(VentaFinanciada() with { CuentaCorriente = null })).ShouldBe(["FAC_CUENTA_CORRIENTE_REQUERIDA"]);
        (await CodigosAsync(VentaFinanciada() with { CondicionVentaId = Contado })).ShouldBe(["FAC_CUENTA_CORRIENTE_NO_CORRESPONDE"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Lo_financiado_cuenta_para_cubrir_la_venta_justa()
    {
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([Plan(3)]);
        var conAnticipo = VentaFinanciada(importe: 100m) with { Pagos = [new PagoVenta(Efectivo, 21m, null, null, null)] };

        (await CodigosAsync(conAnticipo)).ShouldBeEmpty();
        (await CodigosAsync(VentaFinanciada(importe: 120.99m))).ShouldBe(["FAC_PAGOS_NO_COINCIDEN"]);
        // Con el interés sumado, como si ya lo hubiera agregado quien vende.
        (await CodigosAsync(VentaFinanciada(importe: 133.10m))).ShouldBe(["FAC_PAGOS_NO_COINCIDEN"]);
    }

    [Fact]
    public async Task Al_consumidor_final_no_se_le_vende_a_cuenta_corriente()
    {
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([Plan(3)]);
        _referencias.GetSucursalAsync(1, Arg.Any<CancellationToken>()).Returns(new SucursalVenta(1, 30));
        _referencias.GetClienteAsync(30, Arg.Any<CancellationToken>()).Returns(new ClienteVenta(30, "CF", "30999999995", 4, "B", true, true));

        (await CodigosAsync(VentaFinanciada() with { ClienteId = null })).ShouldBe(["CCT_CONSUMIDOR_FINAL"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Mas_cuotas_que_centavos_se_rechaza_sin_abrir_la_transaccion()
    {
        _planes.GetAllAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([Plan(3)]);
        _precios.GetPreciosAsync(Arg.Any<int>(), Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, decimal> { [Pan] = 0.02m });

        (await CodigosAsync(VentaFinanciada(importe: 0.02m))).ShouldBe(["CCT_CUOTAS_EXCESIVAS"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Una_letra_sin_regla_es_un_error_de_configuracion()
    {
        _referencias.GetClienteAsync(3, Arg.Any<CancellationToken>()).Returns(new ClienteVenta(3, "Sur", "30712345678", 1, "C", false, true));

        await Should.ThrowAsync<InvalidOperationException>(() => _casoDeUso.ExecuteAsync(Venta(), _ct));
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }
}
