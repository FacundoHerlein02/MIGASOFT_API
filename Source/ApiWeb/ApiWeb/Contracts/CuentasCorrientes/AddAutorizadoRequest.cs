namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Alta de un autorizado. La cuenta viene de la ruta; el cliente se elige con la búsqueda de clientes.</summary>
public sealed record AddAutorizadoRequest : IDatosAutorizadoRequest
{
    /// <summary>Usuario que da de alta. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El cliente que pasa a estar autorizado. No puede ser el titular de la cuenta.</summary>
    public int ClienteId { get; init; }

    public string? Observaciones { get; init; }
}
