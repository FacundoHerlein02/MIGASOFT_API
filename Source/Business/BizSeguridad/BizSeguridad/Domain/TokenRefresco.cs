using System.Security.Cryptography;
using System.Text;

namespace BizSeguridad.Domain;

/// <summary>
/// El refresh token: 256 bits al azar en base64url. En la base solo se guarda su SHA-256 (es aleatorio y largo:
/// no hace falta un hash lento como el de las claves).
/// </summary>
public static class TokenRefresco
{
    private const int Bytes = 32;

    public static string Generar() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(Bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Hashear(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
