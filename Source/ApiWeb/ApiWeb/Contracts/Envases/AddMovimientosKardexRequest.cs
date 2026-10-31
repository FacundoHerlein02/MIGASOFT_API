using BizEnvases.Entities;

namespace ApiWeb.Contracts.Envases
{
    public sealed record AddMovimientosKardexRequest(int UserId,IReadOnlyList<EnvaseKardex> Movimientos);
}
