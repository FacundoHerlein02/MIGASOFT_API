namespace ApiWeb.Contracts.Clientes;

/// <summary>Tipo de dirección de un cliente.</summary>
public sealed record TipoDireccionDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }
}
