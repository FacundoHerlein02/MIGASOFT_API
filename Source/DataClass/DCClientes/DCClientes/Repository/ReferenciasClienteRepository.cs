using BizClientes.Entities;
using BizClientes.Interfaces;
using BizClientes.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCClientes.Repository;

public class ReferenciasClienteRepository(AppDbContext dbContext) : IReferenciasCliente
{
    public Task<bool> ExisteCuitAsync(string cuit, bool esConsumidorFinal, int? excluirClienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.CUIT == cuit && !c.IsDeleted
            && !(esConsumidorFinal && c.EsConsumidorFinal)
            && (excluirClienteId == null || c.Id != excluirClienteId), ct);

    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirClienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Codigo == codigo && !c.IsDeleted
            && (excluirClienteId == null || c.Id != excluirClienteId), ct);

    public Task<bool> EsConsumidorFinalDeSucursalAsync(int clienteId, CancellationToken ct) =>
        dbContext.Sucursal.AnyAsync(s => s.ClienteConsumidorFinalId == clienteId && !s.IsDeleted, ct);

    public Task<string?> GetCodigoCategoriaIvaAsync(int categoriaIvaId, CancellationToken ct) =>
        dbContext.CategoriaIVA.Where(c => c.Id == categoriaIvaId && !c.IsDeleted).Select(c => c.Codigo).FirstOrDefaultAsync(ct);

    public async Task<bool> TieneCuentaCorrienteAsync(int clienteId, CancellationToken ct) =>
        await dbContext.ClienteCuentaCorriente.AnyAsync(cc => cc.ClienteId == clienteId && !cc.IsDeleted, ct)
        || await dbContext.ClienteCuentaCorrienteAutorizado.AnyAsync(a => a.ClienteId == clienteId && !a.IsDeleted, ct);

    public async Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        int categoriaIVAId, IReadOnlyList<ClienteDireccion> direcciones, int? monedaId, CancellationToken ct)
    {
        var inexistentes = new List<ReferenciaInexistente>();

        // Un registro dado de baja cuenta como inexistente: no se puede asignar a un cliente.
        await AgregarInexistentesAsync(inexistentes, "la categoría de IVA",
            [categoriaIVAId], dbContext.CategoriaIVA.Where(x => !x.IsDeleted).Select(x => x.Id), ct);

        await AgregarInexistentesAsync(inexistentes, "la localidad",
            direcciones.Select(d => d.LocalidadId), dbContext.Localidad.Where(x => !x.IsDeleted).Select(x => x.Id), ct);

        await AgregarInexistentesAsync(inexistentes, "el tipo de dirección",
            direcciones.Select(d => d.TipoDireccionId), dbContext.TipoDireccion.Where(x => !x.IsDeleted).Select(x => x.Id), ct);

        // Los tipos de contacto no se chequean acá: ObtenerTiposContactoAsync ya revela cuáles no existen.
        if (monedaId is { } moneda)
            await AgregarInexistentesAsync(inexistentes, "la moneda",
                [moneda], dbContext.Moneda.Where(x => !x.IsDeleted).Select(x => x.Id), ct);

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
