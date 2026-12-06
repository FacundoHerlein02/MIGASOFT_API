using BizSeguridad.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCSeguridad.Repository;

/// <summary>
/// Bloqueo de aplicación de SQL Server (sp_getapplock) sobre un recurso fijo, dueño la transacción: se libera solo con
/// el commit o el rollback. No bloquea filas: solo hace esperar a las otras escrituras de seguridad.
/// </summary>
public class BloqueoSeguridadSql(AppDbContext dbContext) : IBloqueoSeguridad
{
    // Si no se consigue en el tiempo de espera (otra escritura colgada), es inesperado: 500 y se deshace todo.
    private const string TomarBloqueo = """
        DECLARE @resultado INT;
        EXEC @resultado = sp_getapplock @Resource = N'MIGASOFT_SEGURIDAD', @LockMode = N'Exclusive',
            @LockOwner = N'Transaction', @LockTimeout = 15000;
        IF @resultado < 0
            THROW 50001, N'No se pudo tomar el bloqueo de seguridad.', 1;
        """;

    public async Task BloquearAsync(CancellationToken ct)
    {
        // Fuera de una transacción el bloqueo no tendría dueño: es un error de programación del caso de uso.
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("El bloqueo de seguridad se toma dentro de la transacción del caso de uso.");

        await dbContext.Database.ExecuteSqlRawAsync(TomarBloqueo, ct);
    }
}
