namespace ApiWeb.Contracts.Clientes;

/// <summary>Una dirección del cliente dentro de <see cref="AddClienteRequest"/>.</summary>
public sealed record DireccionRequest
{
    /// <summary>null = fila nueva. En la modificación identifica la fila existente; en el alta se ignora.</summary>
    public int? Id { get; init; }
    public int TipoDireccionId { get; init; }

    public string Calle { get; init; } = string.Empty;

    /// <summary>Es texto a propósito: admite "S/N", "1200 bis", "KM 12".</summary>
    public string Numero { get; init; } = string.Empty;

    public string? Piso { get; init; }

    public string? Depto { get; init; }

    public string? Torre { get; init; }

    public string? Sector { get; init; }

    public string? Manzana { get; init; }

    public string CodigoPostal { get; init; } = string.Empty;

    public int LocalidadId { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>Una sola principal por cliente (p. ej. la fiscal); las demás son secundarias. Si no se marca ninguna, el dominio marca la primera.</summary>
    public bool EsPrincipal { get; init; }
}
