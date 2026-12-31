using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCFacturacion.Repository;

public class ReferenciasFacturaRepository(AppDbContext dbContext) : IReferenciasFactura
{
    public Task<SucursalVenta?> GetSucursalAsync(int sucursalId, CancellationToken ct) =>
        dbContext.Sucursal
            .Where(s => s.Id == sucursalId && !s.IsDeleted)
            .Select(s => new SucursalVenta(s.Id, s.ClienteConsumidorFinalId))
            .FirstOrDefaultAsync(ct);

    public Task<ClienteVenta?> GetClienteAsync(int clienteId, CancellationToken ct) =>
        dbContext.Cliente
            .Where(c => c.Id == clienteId && !c.IsDeleted)
            .Select(c => new ClienteVenta(
                c.Id, c.RazonSocial, c.CUIT, c.CategoriaIVAId, c.CategoriaIVA.LetraFactura, c.EsConsumidorFinal, c.Activo))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ArticuloVenta>> GetArticulosAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct) =>
        await dbContext.Articulo
            .Where(a => articuloIds.Contains(a.Id) && !a.IsDeleted)
            .Select(a => new ArticuloVenta(a.Id, a.Codigo, a.Descripcion, a.UnidadMedida.Simbolo, a.ControlaStock, a.Activo,
                a.TratamientoIVA, a.AlicuotaIVAId, a.AlicuotaIVA.Alicuota))
            .ToListAsync(ct);

    public Task<int?> GetMonedaIdAsync(string codigo, CancellationToken ct) =>
        dbContext.Moneda.Where(m => m.Codigo == codigo && m.Activo && !m.IsDeleted).Select(m => (int?)m.Id).FirstOrDefaultAsync(ct);

    public Task<int?> GetTipoComprobanteIdAsync(string codigo, CancellationToken ct) =>
        dbContext.TipoComprobante.Where(t => t.Codigo == codigo && t.Activo && !t.IsDeleted).Select(t => (int?)t.Id).FirstOrDefaultAsync(ct);
}
