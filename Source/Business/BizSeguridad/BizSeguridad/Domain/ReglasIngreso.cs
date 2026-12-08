namespace BizSeguridad.Domain;

/// <summary>Reglas puras del bloqueo por intentos fallidos.</summary>
public static class ReglasIngreso
{
    public static bool EstaBloqueado(DateTime? bloqueadoHastaUtc, DateTime ahoraUtc) => bloqueadoHastaUtc > ahoraUtc;

    /// <summary>Minutos que faltan para el desbloqueo, redondeados hacia arriba: nunca dice "0 minutos" estando bloqueado.</summary>
    public static int MinutosRestantes(DateTime bloqueadoHastaUtc, DateTime ahoraUtc) =>
        Math.Max(1, (int)Math.Ceiling((bloqueadoHastaUtc - ahoraUtc).TotalMinutes));
}
