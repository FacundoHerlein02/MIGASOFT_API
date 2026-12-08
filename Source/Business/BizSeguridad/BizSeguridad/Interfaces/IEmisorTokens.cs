using BizSeguridad.Domain;
using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Firma el token de acceso de una sesión. Nunca vence después del tope de la sesión.</summary>
public interface IEmisorTokens
{
    TokenAcceso Emitir(SesionVigente sesion);
}
