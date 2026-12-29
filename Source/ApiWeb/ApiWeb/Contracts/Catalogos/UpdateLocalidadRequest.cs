namespace ApiWeb.Contracts.Catalogos;

/// <summary>Estado final de una localidad. La provincia no cambia.</summary>
public sealed record UpdateLocalidadRequest
{
    public string Nombre { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = no se ofrece más, pero los clientes que ya la usan la conservan.</summary>
    public bool? Activo { get; init; }
}
