using BizCuentasCorrientes.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCCuentasCorrientes.Repository;

public class ReferenciasCuentaCorrienteRepository(AppDbContext dbContext) : IReferenciasCuentaCorriente
{
    public Task<bool> ExisteClienteAsync(int clienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Id == clienteId && !c.IsDeleted, ct);

    public Task<bool> EsConsumidorFinalAsync(int clienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Id == clienteId && c.EsConsumidorFinal && !c.IsDeleted, ct);

    public Task<bool> ExisteMonedaAsync(int monedaId, CancellationToken ct) =>
        dbContext.Moneda.AnyAsync(m => m.Id == monedaId && !m.IsDeleted, ct);

    public Task<bool> ExisteCuentaAsync(int clienteId, int monedaId, CancellationToken ct) =>
        dbContext.ClienteCuentaCorriente.AnyAsync(
            cc => cc.ClienteId == clienteId && cc.MonedaId == monedaId && !cc.IsDeleted, ct);

    // Una cuota adeuda si su importe supera lo imputado (sin contar imputaciones anuladas).
    // La anulación es de la cabecera: Comprobante.IdNavigation es su Documento (mismo Id).
    // Sum sobre un conjunto vacío: EF lo traduce con COALESCE(..., 0).
    public Task<bool> TieneDeudaPendienteAsync(int cuentaId, CancellationToken ct) =>
        dbContext.ComprobanteVencimiento
            .Where(v => v.Comprobante.ClienteCuentaCorrienteId == cuentaId && !v.Comprobante.IdNavigation.Anulado)
            .AnyAsync(v => v.Importe > v.Imputacion.Where(i => !i.Anulado).Sum(i => i.Importe), ct);

    // Igual que TieneDeudaPendienteAsync, pero solo los comprobantes a nombre del cliente: lo que compró él.
    public Task<bool> TieneDeudaPendienteDeClienteAsync(int cuentaId, int clienteId, CancellationToken ct) =>
        dbContext.ComprobanteVencimiento
            .Where(v => v.Comprobante.ClienteCuentaCorrienteId == cuentaId
                && v.Comprobante.ClienteId == clienteId && !v.Comprobante.IdNavigation.Anulado)
            .AnyAsync(v => v.Importe > v.Imputacion.Where(i => !i.Anulado).Sum(i => i.Importe), ct);

    public Task<bool> EsAutorizadoAsync(int cuentaId, int clienteId, CancellationToken ct) =>
        dbContext.ClienteCuentaCorrienteAutorizado.AnyAsync(
            a => a.ClienteCuentaCorrienteId == cuentaId && a.ClienteId == clienteId && !a.IsDeleted, ct);

    public Task<bool> EsAutorizadoHabilitadoAsync(int cuentaId, int clienteId, CancellationToken ct) =>
        dbContext.ClienteCuentaCorrienteAutorizado.AnyAsync(
            a => a.ClienteCuentaCorrienteId == cuentaId && a.ClienteId == clienteId && a.Activo && !a.IsDeleted, ct);
}
