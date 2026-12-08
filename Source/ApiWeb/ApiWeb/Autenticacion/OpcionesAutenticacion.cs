using System.Text;
using BizSeguridad.Domain;
using Microsoft.IdentityModel.Tokens;

namespace ApiWeb.Autenticacion;

/// <summary>
/// Sección "Autenticacion" del appsettings. La clave de firma del token nunca va en un archivo versionado:
/// sale de user-secrets en desarrollo y de la variable de entorno Autenticacion__ClaveFirma en los servidores.
/// Cambiar un valor = editarlo y reiniciar la API; aplica a las sesiones nuevas.
/// </summary>
public sealed class OpcionesAutenticacion
{
    public const string Seccion = "Autenticacion";

    /// <summary>Emisor y audiencia del token: lo firma la API para sí misma.</summary>
    public const string Emisor = "MIGASOFT";

    // HMAC-SHA256 pide una clave de al menos 256 bits.
    private const int BytesMinimosClaveFirma = 32;

    public string ClaveFirma { get; init; } = string.Empty;

    /// <summary>Tope absoluto de la sesión desde el login: renovar el token no lo estira.</summary>
    public int HorasSesion { get; init; }

    /// <summary>Vida del token de acceso. Cada request igual se valida contra la base: esto solo dice cada cuánto se renueva.</summary>
    public int MinutosToken { get; init; }

    public int IntentosFallidosMaximos { get; init; }

    public int MinutosBloqueo { get; init; }

    /// <summary>Intentos de login por minuto desde una misma IP, aciertos incluidos.</summary>
    public int IngresosPorMinutoPorIp { get; init; }

    /// <summary>Lee y valida la sección. Si falta algo, la API no arranca (igual que sin connection string).</summary>
    public static OpcionesAutenticacion Leer(IConfiguration configuration)
    {
        var opciones = configuration.GetSection(Seccion).Get<OpcionesAutenticacion>() ?? new OpcionesAutenticacion();

        if (Encoding.UTF8.GetByteCount(opciones.ClaveFirma) < BytesMinimosClaveFirma)
            throw new InvalidOperationException(
                $"Falta configurar '{Seccion}:ClaveFirma' (user-secrets o variable de entorno {Seccion}__ClaveFirma) "
                + $"con al menos {BytesMinimosClaveFirma} bytes al azar.");

        if (opciones.HorasSesion <= 0 || opciones.MinutosToken <= 0 || opciones.IntentosFallidosMaximos <= 0
            || opciones.MinutosBloqueo <= 0 || opciones.IngresosPorMinutoPorIp <= 0)
            throw new InvalidOperationException(
                $"Los valores de '{Seccion}' (horas, minutos, intentos e ingresos por minuto) tienen que ser mayores que cero.");

        return opciones;
    }

    public ParametrosIngreso ToParametrosIngreso() =>
        new(IntentosFallidosMaximos, TimeSpan.FromMinutes(MinutosBloqueo), TimeSpan.FromHours(HorasSesion));

    public SymmetricSecurityKey ClaveDeFirma() => new(Encoding.UTF8.GetBytes(ClaveFirma));
}
