namespace BizSeguridad.Domain;

/// <summary>Resultado de comparar una clave contra su hash guardado.</summary>
public enum ResultadoVerificacionClave
{
    Incorrecta,

    Correcta,

    /// <summary>Correcta, pero el hash es de un algoritmo o costo viejo: hay que guardarlo de nuevo con el actual.</summary>
    CorrectaRehashear,
}
