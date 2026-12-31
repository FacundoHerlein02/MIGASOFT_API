namespace ApiWeb.Contracts.Catalogos;

/// <summary>Estado final de una localidad. La provincia no cambia.</summary>
public sealed record UpdateLocalidadRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Nombre { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = no se ofrece más, pero los clientes que ya la usan la conservan.</summary>
    public bool? Activo { get; init; }
}
