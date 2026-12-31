namespace ApiWeb.Contracts.Clientes;

/// <summary>
/// JSON del PUT: el estado FINAL del cliente completo, con la misma forma que <see cref="ClienteDetalleDTO"/>.
/// Direcciones y contactos: con Id = modificar, sin Id = nueva, la que no viene = se da de baja.
/// Cuentas corrientes: solo se modifican las que vienen; las que no vienen no se tocan.
/// </summary>
public sealed record UpdateClienteRequest : IDatosClienteRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Codigo { get; init; } = string.Empty;

    public string CUIT { get; init; } = string.Empty;

    public string RazonSocial { get; init; } = string.Empty;

    public string? NombreFantasia { get; init; }

    public int CategoriaIVAId { get; init; }

    /// <summary>Marca a un cliente fijo para vender a quien no da sus datos. Sin él, queda como estaba.</summary>
    public bool? EsConsumidorFinal { get; init; }

    public DateOnly? FechaNacimiento { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>true por defecto: si la UI no lo manda, no desactiva al cliente por accidente.</summary>
    public bool Activo { get; init; } = true;

    public IReadOnlyList<DireccionRequest> Direcciones { get; init; } = [];

    public IReadOnlyList<ContactoRequest> Contactos { get; init; } = [];

    public IReadOnlyList<CuentaCorrienteModificacionRequest> CuentasCorrientes { get; init; } = [];
}