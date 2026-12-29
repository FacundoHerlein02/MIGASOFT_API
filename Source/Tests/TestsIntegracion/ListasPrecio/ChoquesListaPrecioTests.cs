using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>
/// Dos pedidos iguales a la vez: los dos pasan la validación y al segundo lo frena el índice único. Se llama al repositorio
/// sin validar antes, que es lo que ve el segundo: tiene que devolver el error del catálogo, no una excepción (500).
/// </summary>
public class ChoquesListaPrecioTests(ApiFixture api) : PruebaListaPrecio(api)
{
    private async Task<T> ConAsync<TRepositorio, T>(Func<TRepositorio, Task<T>> accion) where TRepositorio : notnull
    {
        using var scope = Api.Servicios.CreateScope();
        return await accion(scope.ServiceProvider.GetRequiredService<TRepositorio>());
    }

    private Task<Result<ListaPrecio>> InsertarListaAsync(string codigo, bool predeterminada) =>
        ConAsync<IListaPrecioRepository, Result<ListaPrecio>>(r => r.AddAsync(new ListaPrecio
        {
            Codigo = codigo, Descripcion = codigo, MonedaId = Catalogos.PesosId, Activo = true,
            EsPredeterminada = predeterminada, CreateUserId = Operador
        }, Ct));

    [Fact]
    public async Task Listas_con_el_mismo_codigo_o_dos_predeterminadas()
    {
        await CrearListaAsync("GRAL", predeterminada: true);

        (await InsertarListaAsync("GRAL", predeterminada: false)).Errors.ShouldBe([Errors.ListasPrecio.CodigoEnUso]);
        (await InsertarListaAsync("OTRA", predeterminada: true)).Errors.ShouldBe([Errors.ListasPrecio.PredeterminadaEnUso]);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ListaPrecio", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task El_mismo_precio_cargado_dos_veces_no_guarda_ninguno_del_segundo_lote()
    {
        var lista = await CrearListaAsync("GRAL");
        var pan = await CrearArticuloAsync("PAN01");
        var torta = await CrearArticuloAsync("TOR01", "Torta");
        await CargarPrecioAsync(lista, pan, 100);

        var segundo = await ConAsync<IPrecioRepository, Result<IReadOnlyList<int>>>(r =>
            r.AddAsync(Operador, lista, [new PrecioNuevo(torta, 1), new PrecioNuevo(pan, 1)], Ct));

        segundo.Errors.ShouldBe([Errors.ListasPrecio.PreciosDuplicados]);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ListaPrecioDetalle", Ct)).ShouldBe(1);
    }
}
