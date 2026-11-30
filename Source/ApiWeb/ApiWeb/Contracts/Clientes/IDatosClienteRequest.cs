namespace ApiWeb.Contracts.Clientes;

/// <summary>Datos comunes del alta y la modificación de cliente, para validarlos con un único validador.</summary>
public interface IDatosClienteRequest
{
    string Codigo { get; }
    string CUIT { get; }
    string RazonSocial { get; }
    string? NombreFantasia { get; }
    int CategoriaIVAId { get; }
    DateOnly? FechaNacimiento { get; }
    string? Observaciones { get; }
    IReadOnlyList<DireccionRequest> Direcciones { get; }
    IReadOnlyList<ContactoRequest> Contactos { get; }
}
