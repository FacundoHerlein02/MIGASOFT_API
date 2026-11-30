using ApiWeb.Contracts.Envases;
using BizEnvases.Entities;

namespace ApiWeb.Presenters.Envases;

/// <summary>
/// Traduce envases, movimientos y tipos de movimiento al contrato JSON, sin los campos de auditoría.
/// Funciones puras que usa el controller, igual que CuentaCorrientePresenter.
/// </summary>
public static class EnvasePresenter
{
    public static EnvaseDTO Present(Envase envase) => new()
    {
        Id = envase.Id,
        Codigo = envase.Codigo,
        Descripcion = envase.Descripcion,
        RowVersion = envase.RowVersion
    };

    public static IReadOnlyList<EnvaseDTO> PresentLista(IEnumerable<Envase> envases) => [.. envases.Select(Present)];

    public static MovimientoKardexDTO PresentMovimiento(EnvaseKardex movimiento) => new()
    {
        Id = movimiento.Id,
        ClienteId = movimiento.ClienteId,
        EnvaseId = movimiento.EnvaseId,
        SucursalId = movimiento.SucursalId,
        TipoMovimientoId = movimiento.TipoMovimientoId,
        FechaMovimiento = movimiento.FechaMovimiento,
        Cantidad = movimiento.Cantidad,
        Observaciones = movimiento.Observaciones
    };

    public static IReadOnlyList<MovimientoKardexDTO> PresentMovimientos(IEnumerable<EnvaseKardex> movimientos) =>
        [.. movimientos.Select(PresentMovimiento)];

    public static TipoMovimientoKardexDTO PresentTipo(EnvaseKardexTipoMov tipo) => new()
    {
        Id = tipo.Id,
        Descripcion = tipo.Descripcion,
        Impacto = tipo.Impacto
    };

    public static IReadOnlyList<TipoMovimientoKardexDTO> PresentTipos(IEnumerable<EnvaseKardexTipoMov> tipos) =>
        [.. tipos.Select(PresentTipo)];
}
