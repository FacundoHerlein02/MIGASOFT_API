namespace ApiWeb.Contracts.Clientes;

/// <summary>Dirección de un cliente. El Id identifica la fila al modificar.</summary>
public sealed record DireccionDTO
{
    public required int Id { get; init; }
    public required int TipoDireccionId { get; init; }
    public required string Calle { get; init; }
    public required string Numero { get; init; }
    public required string? Piso { get; init; }
    public required string? Depto { get; init; }
    public required string? Torre { get; init; }
    public required string? Sector { get; init; }
    public required string? Manzana { get; init; }
    public required string CodigoPostal { get; init; }
    public required int LocalidadId { get; init; }
    public required string? Observaciones { get; init; }
    public required bool EsPrincipal { get; init; }
}
