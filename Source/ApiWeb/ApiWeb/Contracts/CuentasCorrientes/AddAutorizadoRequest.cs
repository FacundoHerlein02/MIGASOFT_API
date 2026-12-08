namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Alta de un autorizado. La cuenta viene de la ruta; el cliente se elige con la búsqueda de clientes.</summary>
public sealed record AddAutorizadoRequest : IDatosAutorizadoRequest
{
    /// <summary>El cliente que pasa a estar autorizado. No puede ser el titular de la cuenta.</summary>
    public int ClienteId { get; init; }

    public string? Observaciones { get; init; }
}
