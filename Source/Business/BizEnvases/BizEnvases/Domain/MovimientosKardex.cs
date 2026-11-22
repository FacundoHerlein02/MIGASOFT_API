using BizEnvases.Entities;

namespace BizEnvases.Domain;

/// <summary>
/// Reglas puras del kardex: convierten un lote de movimientos en los cambios netos de stock y de saldo del cliente.
/// Quien llama debe validar antes cada tipo de movimiento con <see cref="ImpactoMovimiento.EsValido"/>.
/// </summary>
public static class MovimientosKardex
{
    /// <summary>Un delta por envase y sucursal: 'S' suma stock, 'R' lo resta.</summary>
    public static IReadOnlyList<DeltaStock> CalcularDeltasStock(
        IEnumerable<EnvaseKardex> movimientos, IReadOnlyDictionary<string, string> impactoPorTipo) =>
        movimientos
            .GroupBy(m => (m.EnvaseId, m.SucursalId))
            .Select(g => new DeltaStock(
                g.Key.EnvaseId,
                g.Key.SucursalId,
                g.Sum(m => impactoPorTipo[m.TipoMovimientoId] == ImpactoMovimiento.Suma ? m.Cantidad : -m.Cantidad)))
            .ToList();

    /// <summary>
    /// Un delta por cliente y envase: 'R' sube la deuda, 'S' la baja.
    /// Un movimiento sin cliente (ClienteId null o 0) es un ajuste y nunca toca el saldo.
    /// </summary>
    public static IReadOnlyList<DeltaSaldo> CalcularDeltasSaldo(
        IEnumerable<EnvaseKardex> movimientos, IReadOnlyDictionary<string, string> impactoPorTipo) =>
        movimientos
            .Where(m => m.ClienteId is > 0)
            .GroupBy(m => (ClienteId: m.ClienteId!.Value, m.EnvaseId))
            .Select(g => new DeltaSaldo(
                g.Key.ClienteId,
                g.Key.EnvaseId,
                g.Sum(m => impactoPorTipo[m.TipoMovimientoId] == ImpactoMovimiento.Resta ? m.Cantidad : -m.Cantidad)))
            .ToList();
}
