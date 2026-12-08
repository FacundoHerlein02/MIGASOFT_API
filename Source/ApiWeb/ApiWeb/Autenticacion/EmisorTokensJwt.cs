using System.Globalization;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApiWeb.Autenticacion;

/// <summary>Firma el token de acceso (JWT con HMAC-SHA256). Sin estado: una sola instancia para toda la API.</summary>
public sealed class EmisorTokensJwt(IOptions<OpcionesAutenticacion> opciones, TimeProvider timeProvider) : IEmisorTokens
{
    private readonly JsonWebTokenHandler _handler = new();

    public TokenAcceso Emitir(SesionVigente sesion)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var porVida = ahoraUtc.AddMinutes(opciones.Value.MinutosToken);
        // Nunca vence después del tope de la sesión.
        var expiraUtc = porVida < sesion.ExpiraUtc ? porVida : sesion.ExpiraUtc;

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = OpcionesAutenticacion.Emisor,
            Audience = OpcionesAutenticacion.Emisor,
            IssuedAt = ahoraUtc,
            NotBefore = ahoraUtc,
            Expires = expiraUtc,
            Claims = new Dictionary<string, object>
            {
                [ClaimsSesion.UsuarioId] = sesion.UsuarioId.ToString(CultureInfo.InvariantCulture),
                [ClaimsSesion.SesionId] = sesion.SesionId.ToString(),
                [ClaimsSesion.SecurityStamp] = sesion.SecurityStamp.ToString()
            },
            SigningCredentials = new SigningCredentials(opciones.Value.ClaveDeFirma(), SecurityAlgorithms.HmacSha256)
        });

        return new TokenAcceso(token, expiraUtc);
    }
}
