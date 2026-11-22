using BizClientes.Commands;
using BizClientes.Interfaces;
using BizClientes.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCClientes.Repository;

public class ReferenciasAltaClienteRepository(AppDbContext dbContext) : IReferenciasAltaCliente
{
    public Task<bool> ExisteCuitAsync(string cuit, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.CUIT == cuit && !c.IsDeleted, ct);

    public Task<bool> ExisteCodigoAsync(string codigo, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Codigo == codigo && !c.IsDeleted, ct);

    public async Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        AltaClienteCommand comando, CancellationToken ct)
    {
        var inexistentes = new List<ReferenciaInexistente>();

        await AgregarInexistentesAsync(inexistentes, "la categoría de IVA",
            [comando.Cliente.CategoriaIVAId], dbContext.CategoriaIVA.Select(x => x.Id), ct);

        await AgregarInexistentesAsync(inexistentes, "la localidad",
            comando.Direcciones.Select(d => d.LocalidadId), dbContext.Localidad.Select(x => x.Id), ct);

        await AgregarInexistentesAsync(inexistentes, "el tipo de dirección",
            comando.Direcciones.Select(d => d.TipoDireccionId), dbContext.TipoDireccion.Select(x => x.Id), ct);

        // Los tipos de contacto no se chequean acá: ObtenerTiposContactoAsync ya revela cuáles no existen.
        if (comando.CuentaCorriente is not null)
            await AgregarInexistentesAsync(inexistentes, "la moneda",
                [comando.CuentaCorriente.MonedaId], dbContext.Moneda.Select(x => x.Id), ct);

        return inexistentes;
    }

    public async Task<IReadOnlyList<TipoContactoFormato>> ObtenerTiposContactoAsync(
        IEnumerable<int> tipoContactoIds, CancellationToken ct)
    {
        var ids = tipoContactoIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];

        return await dbContext.TipoContacto
            .Where(t => ids.Contains(t.Id) && !t.IsDeleted)
            .Select(t => new TipoContactoFormato(t.Id, t.Descripcion,t.Formato))
            .ToListAsync(ct);
    }

    private static async Task AgregarInexistentesAsync(
        List<ReferenciaInexistente> inexistentes,
        string campo,
        IEnumerable<int> idsPedidos,
        IQueryable<int> idsTabla,
        CancellationToken ct)
    {
        var pedidos = idsPedidos.Distinct().ToList();
        if (pedidos.Count == 0)
            return;

        var encontrados = await idsTabla.Where(id => pedidos.Contains(id)).ToListAsync(ct);

        inexistentes.AddRange(pedidos.Except(encontrados).Select(id => new ReferenciaInexistente(campo, id)));
    }
}
