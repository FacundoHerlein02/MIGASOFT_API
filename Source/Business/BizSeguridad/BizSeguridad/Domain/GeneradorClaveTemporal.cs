using System.Security.Cryptography;

namespace BizSeguridad.Domain;

/// <summary>
/// Clave temporal de un reseteo: el admin la dicta o la manda por mensaje, así que va en tres bloques de cuatro y sin
/// caracteres que se confunden (0/O/o, 1/l/I/i). 55 símbolos en 12 posiciones: unos 69 bits de azar criptográfico.
/// </summary>
public static class GeneradorClaveTemporal
{
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    private const int CaracteresPorBloque = 4;

    private const int Bloques = 3;

    public static string Generar() =>
        string.Join('-', Enumerable.Range(0, Bloques)
            .Select(_ => RandomNumberGenerator.GetString(Alfabeto, CaracteresPorBloque)));
}
