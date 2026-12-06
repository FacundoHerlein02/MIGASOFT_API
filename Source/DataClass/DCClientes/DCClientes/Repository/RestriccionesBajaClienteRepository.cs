using BizClientes.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCClientes.Repository;

public class RestriccionesBajaClienteRepository(AppDbContext dbContext) : IRestriccionesBajaCliente
{
    public Task<bool> TieneEnvasesAdeudadosAsync(int clienteId, CancellationToken ct) =>
        dbContext.ClienteEnvaseSaldo.AnyAsync(s => s.ClienteId == clienteId && s.CantidadPrestada > 0, ct);

    // Toda la deuda por la que responde: lo que compró él (en su cuenta o en una ajena, como autorizado) y lo que
    // compraron sus autorizados en sus cuentas, porque el titular responde por ellos.
    // Una cuota adeuda si su importe supera lo imputado (sin contar imputaciones anuladas).
    // La anulación es de la cabecera: Comprobante.IdNavigation es su Documento (mismo Id).
    // Sum sobre un conjunto vacío: EF lo traduce con COALESCE(..., 0).
    public Task<bool> TieneDeudaPendienteAsync(int clienteId, CancellationToken ct) =>
        dbContext.ComprobanteVencimiento
            .Where(v => (v.Comprobante.ClienteId == clienteId || v.Comprobante.ClienteCuentaCorriente!.ClienteId == clienteId)
                && !v.Comprobante.IdNavigation.Anulado)
            .AnyAsync(v => v.Importe > v.Imputacion.Where(i => !i.Anulado).Sum(i => i.Importe), ct);
}