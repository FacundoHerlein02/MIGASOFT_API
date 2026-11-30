using BizEnvases.Commands;
using BizEnvases.Entities;

namespace ApiWeb.Contracts.Envases;

/// <summary>Traduce los requests de envases a la entrada de los casos de uso.</summary>
public static class EnvaseRequestExtensions
{
    public static AltaEnvaseCommand ToCommand(this AddEnvaseRequest request) =>
        new(request.UserId, request.Codigo, request.Descripcion);

    /// <summary>El Id del envase viene de la ruta, no del body.</summary>
    public static ModificacionEnvaseCommand ToCommand(this UpdateEnvaseRequest request, int envaseId) =>
        new(request.UserId, envaseId, request.RowVersion, request.Codigo, request.Descripcion);

    public static IReadOnlyList<EnvaseKardex> ToEntities(this AddMovimientosKardexRequest request) =>
        [.. request.Movimientos.Select(m => new EnvaseKardex
        {
            ClienteId = m.ClienteId,
            EnvaseId = m.EnvaseId,
            SucursalId = m.SucursalId,
            TipoMovimientoId = m.TipoMovimientoId,
            FechaMovimiento = m.FechaMovimiento,
            Cantidad = m.Cantidad,
            Observaciones = m.Observaciones
        })];
}
