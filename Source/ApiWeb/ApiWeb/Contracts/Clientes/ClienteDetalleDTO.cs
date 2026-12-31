namespace ApiWeb.Contracts.Clientes;

/// <summary>
/// Cliente completo para la pantalla de modificación. Tiene la misma forma que el request del PUT,
/// así la UI edita este objeto y lo devuelve. Sin campos de auditoría.
/// </summary>
public sealed record ClienteDetalleDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string CUIT { get; init; }
    public required string RazonSocial { get; init; }
    public required string? NombreFantasia { get; init; }
    public required int CategoriaIVAId { get; init; }

    /// <summary>true = el cliente fijo para vender a quien no da sus datos.</summary>
    public required bool EsConsumidorFinal { get; init; }

    public required DateOnly? FechaNacimiento { get; init; }
    public required string? Observaciones { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Versión del cliente (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }

    public required IReadOnlyList<DireccionDTO> Direcciones { get; init; }
    public required IReadOnlyList<ContactoDTO> Contactos { get; init; }
    public required IReadOnlyList<CuentaCorrienteDTO> CuentasCorrientes { get; init; }
}
