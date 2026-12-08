using System.Text;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ApiWeb.Autenticacion;

/// <summary>
/// Adaptador del <see cref="PasswordHasher{TUser}"/> de ASP.NET (PBKDF2-HMAC-SHA512 con sal aleatoria).
/// El formato guarda el algoritmo y las iteraciones: si se sube el costo, los hashes viejos piden rehashearse.
/// </summary>
public sealed class HasherClaves : IHasherClaves
{
    // Recomendación de OWASP para PBKDF2-HMAC-SHA512.
    public const int Iteraciones = 210_000;

    // PasswordHasher pide un usuario, pero el formato V3 no lo usa.
    private static readonly object SinUsuario = new();

    private readonly PasswordHasher<object> _hasher = new(Options.Create(new PasswordHasherOptions
    {
        CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
        IterationCount = Iteraciones,
    }));

    public string Hashear(string clave) => _hasher.HashPassword(SinUsuario, Normalizar(clave));

    public ResultadoVerificacionClave Verificar(string hash, string clave) =>
        _hasher.VerifyHashedPassword(SinUsuario, hash, Normalizar(clave)) switch
        {
            PasswordVerificationResult.Success => ResultadoVerificacionClave.Correcta,
            PasswordVerificationResult.SuccessRehashNeeded => ResultadoVerificacionClave.CorrectaRehashear,
            _ => ResultadoVerificacionClave.Incorrecta,
        };

    // NIST pide normalizar: la misma letra puede llegar compuesta o con el acento aparte según el teclado.
    private static string Normalizar(string clave) => clave.Normalize(NormalizationForm.FormKC);
}
