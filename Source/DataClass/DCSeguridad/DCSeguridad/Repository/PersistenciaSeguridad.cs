using BizCore.Results;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DCSeguridad.Repository;

/// <summary>Guardado común de los repositorios de seguridad: traduce los choques de versión y de índices únicos a errores.</summary>
internal static class PersistenciaSeguridad
{
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    /// <summary>
    /// SaveChanges que devuelve el error del catálogo en vez de lanzar. Si falla, descarta lo pendiente del contexto
    /// compartido del request: la transacción se deshace y nada de eso tiene que volver a intentarse.
    /// </summary>
    public static async Task<AppError?> GuardarAsync(
        AppDbContext dbContext, IReadOnlyDictionary<string, AppError> erroresPorIndice, CancellationToken ct)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Va primero: hereda de DbUpdateException.
            dbContext.ChangeTracker.Clear();
            return Errors.Generales.RegistroModificado;
        }
        catch (DbUpdateException ex) when (ErrorPorIndice(ex, erroresPorIndice) is { } error)
        {
            dbContext.ChangeTracker.Clear();
            return error;
        }
    }

    private static AppError? ErrorPorIndice(DbUpdateException ex, IReadOnlyDictionary<string, AppError> erroresPorIndice) =>
        ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
            ? erroresPorIndice.FirstOrDefault(e => sql.Message.Contains(e.Key)).Value
            : null;
}
