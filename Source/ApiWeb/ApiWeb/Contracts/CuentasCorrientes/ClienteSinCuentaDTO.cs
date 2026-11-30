namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Cliente elegible como titular en el alta de una cuenta corriente.</summary>
public sealed record ClienteSinCuentaDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string RazonSocial { get; init; }
    public required string CUIT { get; init; }
}
