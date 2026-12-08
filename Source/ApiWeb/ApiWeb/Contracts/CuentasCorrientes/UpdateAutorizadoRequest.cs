namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Modificación de un autorizado. No tiene ClienteId: para cambiar de cliente se desvincula y se autoriza otro.</summary>
public sealed record UpdateAutorizadoRequest : IDatosAutorizadoRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string? Observaciones { get; init; }

    /// <summary>false = suspendido: sigue vinculado (y debiendo) pero no puede comprar. true por defecto, para no suspenderlo por accidente.</summary>
    public bool Activo { get; init; } = true;
}
