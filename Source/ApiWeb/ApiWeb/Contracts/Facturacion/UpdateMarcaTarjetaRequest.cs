namespace ApiWeb.Contracts.Facturacion;

/// <summary>Estado final de una marca de tarjeta.</summary>
public sealed record UpdateMarcaTarjetaRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>Única entre las vigentes, sin distinguir mayúsculas.</summary>
    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = no se ofrece para cobrar, y sus planes tampoco.</summary>
    public bool? Activo { get; init; }
}
