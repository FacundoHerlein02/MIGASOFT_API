using BizListaPrecio.Commands;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;
using BizListaPrecio.UseCases;
using NSubstitute;

namespace TestsUnidad.ListasPrecio;

/// <summary>De qué lista sale cada precio, y que no se consulte la predeterminada por lo que ya tiene precio.</summary>
public class ResolvedorPreciosTests
{
    private const int Cliente = 1;
    private const int Pesos = 1;
    private const int Mayorista = 10;
    private const int General = 20;
    private const int Pan = 100;
    private const int Torta = 200;

    private readonly IListaPrecioRepository _listas = Substitute.For<IListaPrecioRepository>();
    private readonly IPrecioRepository _precios = Substitute.For<IPrecioRepository>();
    private readonly IClienteListaPrecioRepository _listasCliente = Substitute.For<IClienteListaPrecioRepository>();
    private readonly ResolvedorPrecios _resolvedor;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public ResolvedorPreciosTests()
    {
        _resolvedor = new ResolvedorPrecios(_listas, _precios, _listasCliente);
        _listasCliente.ExisteClienteAsync(Cliente, Arg.Any<CancellationToken>()).Returns(true);
        _listas.ExisteMonedaAsync(Pesos, Arg.Any<CancellationToken>()).Returns(true);
        _precios.GetCodigosArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, string> { [Pan] = "PAN", [Torta] = "TOR" });
        Asignadas(Lista(Mayorista));
        _listas.GetPredeterminadaAsync(Pesos, Arg.Any<CancellationToken>()).Returns(Lista(General));
        Precios(Mayorista, []);
        Precios(General, []);
    }

    private static ListaPrecio Lista(int id, int monedaId = Pesos) => new()
    {
        Id = id, Codigo = $"L{id}", Descripcion = $"Lista {id}", MonedaId = monedaId, Activo = true, EsPredeterminada = id == General
    };

    private void Asignadas(params ListaPrecio[] listas) =>
        _listasCliente.GetListasAsync(Cliente, false, Arg.Any<CancellationToken>()).Returns(listas);

    // Como el repositorio real: solo devuelve los artículos pedidos que tienen precio.
    private void Precios(int listaId, Dictionary<int, decimal> precios) =>
        _precios.GetPreciosAsync(listaId, Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(l => precios.Where(p => l.Arg<IReadOnlyCollection<int>>().Contains(p.Key)).ToDictionary());

    private Task<BizCore.Results.Result<IReadOnlyList<PrecioResuelto>>> ResolverAsync(params int[] articulos) =>
        _resolvedor.ExecuteAsync(new ConsultaPreciosCliente(Cliente, Pesos, null, articulos), _ct);

    [Fact]
    public async Task Gana_la_lista_del_cliente_y_la_predeterminada_solo_completa_lo_que_falta()
    {
        Precios(Mayorista, new() { [Pan] = 80 });
        Precios(General, new() { [Pan] = 100, [Torta] = 500 });

        (await ResolverAsync(Torta, Pan, Torta)).Value.ShouldBe(
            [new PrecioResuelto(Torta, 500, General, true), new PrecioResuelto(Pan, 80, Mayorista, false)]);

        await _precios.Received(1).GetPreciosAsync(
            General, Arg.Is<IReadOnlyCollection<int>>(ids => ids.Single() == Torta), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_la_lista_del_cliente_cubre_todo_no_se_consulta_la_predeterminada()
    {
        Precios(Mayorista, new() { [Pan] = 80 });

        (await ResolverAsync(Pan)).Value.ShouldBe([new PrecioResuelto(Pan, 80, Mayorista, false)]);

        await _precios.DidNotReceive().GetPreciosAsync(General, Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Un_precio_cero_es_un_precio_y_no_cae_en_la_predeterminada()
    {
        Precios(Mayorista, new() { [Pan] = 0 });
        Precios(General, new() { [Pan] = 100 });

        (await ResolverAsync(Pan)).Value.ShouldBe([new PrecioResuelto(Pan, 0, Mayorista, false)]);
    }

    [Fact]
    public async Task Si_el_cliente_tiene_asignada_la_predeterminada_el_precio_lo_indica()
    {
        Asignadas(Lista(General));
        Precios(General, new() { [Pan] = 100 });

        (await ResolverAsync(Pan)).Value.ShouldBe([new PrecioResuelto(Pan, 100, General, true)]);
    }

    [Fact]
    public async Task Sin_lista_ni_predeterminada_no_hay_precio()
    {
        Asignadas(Lista(Mayorista, monedaId: 2));
        _listas.GetPredeterminadaAsync(Pesos, Arg.Any<CancellationToken>()).Returns((ListaPrecio?)null);
        Precios(Mayorista, new() { [Pan] = 80 });

        (await ResolverAsync(Pan)).Errors.Select(e => e.Code).ShouldBe(["LPR_ARTICULO_SIN_PRECIO"]);
    }
}
