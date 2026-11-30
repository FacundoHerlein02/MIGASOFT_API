namespace ApiWeb.Contracts.Envases;

/// <summary>
/// JSON que manda la UI para dar de alta un envase.
/// Los valores por defecto hacen que el JSON siempre se deserialice: los faltantes los reporta FluentValidation.
/// </summary>
public sealed record AddEnvaseRequest : IDatosEnvaseRequest
{
    /// <summary>Usuario que realiza el alta. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
}
