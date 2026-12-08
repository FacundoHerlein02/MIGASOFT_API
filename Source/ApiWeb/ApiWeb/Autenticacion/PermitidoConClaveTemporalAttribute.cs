namespace ApiWeb.Autenticacion;

/// <summary>
/// Marca las pocas acciones que se pueden usar con una clave temporal (DebeCambiarClave): ver la sesión, cambiar la
/// clave y cerrar la sesión. Todo lo demás responde 403 SEG_DEBE_CAMBIAR_CLAVE (ver RestriccionClaveTemporalFilter).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PermitidoConClaveTemporalAttribute : Attribute;
