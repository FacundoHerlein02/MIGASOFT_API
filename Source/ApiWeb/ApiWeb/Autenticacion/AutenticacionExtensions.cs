using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizCore.Results;
using BizSeguridad.Interfaces;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ApiWeb.Autenticacion;

/// <summary>
/// Token de acceso (JWT) validado en cada request contra la base, y límite de intentos de login por IP.
/// Los errores salen con el mismo ApiResponse que el resto de la API.
/// </summary>
public static class AutenticacionExtensions
{
    /// <summary>Política de rate limiting del login.</summary>
    public const string PoliticaIngreso = "ingreso";

    private const string SinIp = "sin-ip";

    // Los primeros 8 bytes de una IPv6: el /64 que se le asigna a un cliente.
    private const int BytesPrefijoIPv6 = 8;

    // Margen para relojes apenas desfasados entre servidores; el default de 5 minutos estiraría la vida del token.
    private static readonly TimeSpan ToleranciaReloj = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddAutenticacionMigasoft(this IServiceCollection services, IConfiguration configuration)
    {
        var opciones = OpcionesAutenticacion.Leer(configuration);
        services.AddSingleton(Options.Create(opciones));
        services.AddSingleton(opciones.ToParametrosIngreso());
        services.AddSingleton<IEmisorTokens, EmisorTokensJwt>();
        services.AddScoped<SesionActual>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                // Los claims quedan con su nombre corto (sub, sid), sin traducirlos a los de Microsoft.
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = OpcionesAutenticacion.Emisor,
                    ValidAudience = OpcionesAutenticacion.Emisor,
                    IssuerSigningKey = opciones.ClaveDeFirma(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = ToleranciaReloj
                };
                jwt.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidarSesionAsync,
                    OnChallenge = ResponderSesionInvalidaAsync
                };
            });
        // Todo endpoint exige token salvo [AllowAnonymous]: uno nuevo sin atributos nace cerrado, no abierto.
        // El permiso de cada acción lo pide [RequierePermiso] (lo controla TestsArquitectura/AutorizacionEndpointsTests).
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddRateLimiter(limitador =>
        {
            limitador.AddPolicy(PoliticaIngreso, http => RateLimitPartition.GetFixedWindowLimiter(
                ClaveDeLimite(http.Connection.RemoteIpAddress),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = opciones.IngresosPorMinutoPorIp,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
            limitador.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limitador.OnRejected = async (contexto, ct) =>
            {
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    contexto.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                await contexto.HttpContext.Response.WriteAsJsonAsync(Respuesta(Errors.Seguridad.DemasiadosIntentos), ct);
            };
        });

        return services;
    }

    /// <summary>
    /// A quién se le cuentan los intentos: la IP del cliente (la real detrás de un proxy de confianza, ver
    /// ProxiesExtensions). Una IPv6 cuenta por su bloque /64: un cliente suele tener el bloque entero y, si no, rotaría
    /// la dirección para tener intentos nuevos.
    /// </summary>
    private static string ClaveDeLimite(IPAddress? ip)
    {
        if (ip is null)
            return SinIp;
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetworkV6)
            return ip.ToString();

        var bytes = ip.GetAddressBytes();
        Array.Clear(bytes, BytesPrefijoIPv6, bytes.Length - BytesPrefijoIPv6);
        return $"{new IPAddress(bytes)}/64";
    }

    /// <summary>La firma y el vencimiento ya los validó JwtBearer: falta confirmar contra la base que la sesión sigue viva.</summary>
    private static async Task ValidarSesionAsync(TokenValidatedContext contexto)
    {
        var principal = contexto.Principal!;
        if (!int.TryParse(principal.FindFirst(ClaimsSesion.UsuarioId)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var usuarioId)
            || !Guid.TryParse(principal.FindFirst(ClaimsSesion.SesionId)?.Value, out var sesionId)
            || !Guid.TryParse(principal.FindFirst(ClaimsSesion.SecurityStamp)?.Value, out var securityStamp))
        {
            contexto.Fail("El token no trae la sesión.");
            return;
        }

        var servicios = contexto.HttpContext.RequestServices;
        var sesion = await servicios.GetRequiredService<ValidarSesionUseCase>()
            .ExecuteAsync(sesionId, usuarioId, securityStamp, contexto.HttpContext.RequestAborted);
        if (sesion is null)
        {
            contexto.Fail("La sesión se cerró, venció o cambió el SecurityStamp.");
            return;
        }

        servicios.GetRequiredService<SesionActual>().Sesion = sesion;
    }

    private static async Task ResponderSesionInvalidaAsync(JwtBearerChallengeContext contexto)
    {
        // Reemplaza el 401 vacío de JwtBearer por el ApiResponse de siempre (la UI decide por el código).
        contexto.HandleResponse();
        contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
        contexto.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
        await contexto.Response.WriteAsJsonAsync(Respuesta(Errors.Seguridad.SesionInvalida), contexto.HttpContext.RequestAborted);
    }

    private static ApiResponse<object> Respuesta(AppError error) => new()
    {
        IsSuccess = false,
        Message = error.Message,
        Errors = [error.ToApiError()]
    };
}
