namespace ApiWeb.Contracts.Facturacion;

/// <summary>Lo único que cambia de un plan después del alta. Para otro interés se carga otro plan.</summary>
public sealed record UpdatePlanFinanciacionRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>Única entre los planes vigentes, sin distinguir mayúsculas.</summary>
    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = no se ofrece en ventas nuevas.</summary>
    public bool? Activo { get; init; }
}
