namespace ApiWeb.Contracts.Clientes;

/// <summary>Contacto de un cliente. Se expone el valor tal como lo cargó el usuario; el normalizado es interno.</summary>
public sealed record ContactoDTO
{
    public required int Id { get; init; }
    public required int TipoContactoId { get; init; }
    public required string Valor { get; init; }
    public required bool EsPrincipal { get; init; }
}
