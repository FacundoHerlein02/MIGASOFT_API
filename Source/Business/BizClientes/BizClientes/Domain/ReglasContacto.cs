using System.Net.Mail;

namespace BizClientes.Domain;

/// <summary>Reglas puras para validar y normalizar el valor de un contacto según su formato.</summary>
public static class ReglasContacto
{
    private const int TelefonoMinimoDigitos = 6;
    private const int TelefonoMaximoDigitos = 15;
    private const string EsquemaWebPorDefecto = "https://";

    private static readonly char[] SeparadoresTelefono = [' ', '-', '(', ')', '+', '.'];

    /// <summary>
    /// Devuelve el valor normalizado (el que se guarda en ValorNormalizado),
    /// o null si el valor no es válido para el formato.
    /// </summary>
    public static string? Normalizar(string valor, string formato)
    {
        var limpio = valor.Trim();

        return formato switch
        {
            FormatoContacto.Email => NormalizarEmail(limpio),
            FormatoContacto.Telefono => NormalizarTelefono(limpio),
            FormatoContacto.Web => NormalizarWeb(limpio),
            _ => limpio.Length > 0 ? limpio.ToLowerInvariant() : null
        };
    }

    // La segunda condición rechaza formatos con nombre visible, como "Juan <juan@mail.com>".
    private static string? NormalizarEmail(string valor) =>
        MailAddress.TryCreate(valor, out var mail) && mail.Address == valor
            ? mail.Address.ToLowerInvariant()
            : null;

    // Solo dígitos y separadores; se guardan únicamente los dígitos.
    private static string? NormalizarTelefono(string valor)
    {
        if (!valor.All(c => char.IsAsciiDigit(c) || SeparadoresTelefono.Contains(c)))
            return null;

        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);

        return digitos.Length is >= TelefonoMinimoDigitos and <= TelefonoMaximoDigitos ? digitos : null;
    }

    // Acepta "www.empresa.com" agregando https://; exige http(s) y un dominio con punto.
    private static string? NormalizarWeb(string valor)
    {
        var conEsquema = valor.Contains("://") ? valor : EsquemaWebPorDefecto + valor;

        return Uri.TryCreate(conEsquema, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.Host.Contains('.')
                ? uri.AbsoluteUri
                : null;
    }
}
