namespace ApiWeb.Contracts.Envases;

/// <summary>Campos comunes al alta y la modificación de un envase, para validarlos con las mismas reglas.</summary>
public interface IDatosEnvaseRequest
{
    int UserId { get; }
    string Codigo { get; }
    string Descripcion { get; }
}
