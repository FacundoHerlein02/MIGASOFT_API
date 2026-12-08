using ApiWeb.Autenticacion;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace TestsIntegracion.Seguridad;

/// <summary>El hash de claves real (PBKDF2): sin base ni HTTP, pero con el adaptador que registra la API.</summary>
public class HasherClavesTests
{
    private readonly HasherClaves _hasher = new();

    [Fact]
    public void Verifica_la_clave_correcta_y_rechaza_otra()
    {
        var hash = _hasher.Hashear("una clave larga");

        _hasher.Verificar(hash, "una clave larga").ShouldBe(ResultadoVerificacionClave.Correcta);
        _hasher.Verificar(hash, "una clave Larga").ShouldBe(ResultadoVerificacionClave.Incorrecta);
    }

    [Fact]
    public void La_misma_clave_da_hashes_distintos_y_entra_en_la_columna()
    {
        var primero = _hasher.Hashear("una clave larga");
        var segundo = _hasher.Hashear("una clave larga");

        primero.ShouldNotBe(segundo);
        primero.ShouldNotContain("una clave larga");
        // Usuario.ClaveHash es VARCHAR(256).
        primero.Length.ShouldBeLessThanOrEqualTo(256);
    }

    [Fact]
    public void Un_hash_con_menos_iteraciones_pide_rehashear()
    {
        // Así se migran solas las claves cuando sube el costo: se rehashean en el próximo login correcto.
        var viejo = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 100_000 }))
            .HashPassword(new object(), "una clave larga");

        _hasher.Verificar(viejo, "una clave larga").ShouldBe(ResultadoVerificacionClave.CorrectaRehashear);
    }

    [Fact]
    public void La_misma_letra_escrita_de_dos_formas_Unicode_es_la_misma_clave()
    {
        // "é" compuesta (U+00E9) y "e" + acento combinado (U+0301): distintos teclados mandan una u otra.
        var hash = _hasher.Hashear("panaderia café");

        _hasher.Verificar(hash, "panaderia café").ShouldBe(ResultadoVerificacionClave.Correcta);
    }
}
