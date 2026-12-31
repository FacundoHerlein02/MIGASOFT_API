using BizArticulos.Entities;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCArticulos.Repository;

public class ArticuloRepository(AppDbContext dbContext, TimeProvider timeProvider) : IArticuloRepository
{
    private const string IndiceUnicoCodigo = "UX_Articulo_Codigo";
    private const string IndiceUnicoCodigoBarras = "UX_ArticuloCodigo_Codigo";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    /// <summary>
    /// Guarda el artículo con sus códigos en un único SaveChanges: EF inserta primero el artículo y completa el
    /// ArticuloId de los códigos.
    /// </summary>
    public async Task<Result<int>> AddAsync(int userId, Articulo articulo, IReadOnlyList<ArticuloCodigo> codigos, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var model = new Models.Articulo
        {
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc,
            ArticuloCodigo = [.. codigos.Select(c => NuevoCodigo(c, userId, ahoraUtc))]
        };
        CopiarArticulo(articulo, model);

        dbContext.Articulo.Add(model);

        return await GuardarAsync(ct) is { } error
            ? Result<int>.Failure(error)
            : Result<int>.Success(model.Id);
    }

    /// <summary>Dos consultas proyectadas, en secuencia (un DbContext no admite consultas en paralelo).</summary>
    public async Task<Result<ArticuloDetalle>> GetDetalleAsync(int articuloId, CancellationToken ct)
    {
        var articulo = await dbContext.Articulo
            .Where(a => a.Id == articuloId && !a.IsDeleted)
            .Select(a => new Articulo
            {
                Id = a.Id,
                Codigo = a.Codigo,
                Descripcion = a.Descripcion,
                ArticuloTipoId = a.ArticuloTipoId,
                UnidadMedidaId = a.UnidadMedidaId,
                ControlaStock = a.ControlaStock,
                AlicuotaIVAId = a.AlicuotaIVAId,
                TratamientoIVA = a.TratamientoIVA,
                Activo = a.Activo,
                CreateUserId = a.CreateUserId,
                CreatedDateUtc = a.CreatedDateUtc,
                UpdatedUserId = a.UpdatedUserId,
                UpdatedDateUtc = a.UpdatedDateUtc,
                RowVersion = a.RowVersion
            })
            .FirstOrDefaultAsync(ct);

        if (articulo is null)
            return Result<ArticuloDetalle>.Failure(Errors.Articulos.NoEncontrado);

        var codigos = await dbContext.ArticuloCodigo
            .Where(c => c.ArticuloId == articuloId && !c.IsDeleted)
            .OrderBy(c => c.Id)
            .Select(c => new ArticuloCodigo
            {
                Id = c.Id,
                ArticuloId = c.ArticuloId,
                Codigo = c.Codigo,
                EsInterno = c.EsInterno,
                Activo = c.Activo
            })
            .ToListAsync(ct);

        return Result<ArticuloDetalle>.Success(new ArticuloDetalle(articulo, codigos));
    }

    public Task<bool> ExisteAsync(int articuloId, CancellationToken ct) =>
        dbContext.Articulo.AnyAsync(a => a.Id == articuloId && !a.IsDeleted, ct);

    // El código de barras se compara exacto: el lector manda el código entero, y así usa el índice único.
    public async Task<IReadOnlyList<ArticuloResumen>> BrowseAsync(string texto, int limite, CancellationToken ct) =>
        await dbContext.Articulo
            .Where(a => !a.IsDeleted && (a.Codigo.Contains(texto) || a.Descripcion.Contains(texto)
                || a.ArticuloCodigo.Any(c => !c.IsDeleted && c.Codigo == texto)))
            .OrderBy(a => a.Descripcion)
            .Take(limite)
            .Select(a => new ArticuloResumen(
                a.Id, a.Codigo, a.Descripcion, a.ArticuloTipoId, a.UnidadMedida.Simbolo, a.ControlaStock, a.Activo))
            .ToListAsync(ct);

    /// <summary>
    /// Sincroniza el agregado en dos SaveChanges (dentro de la transacción del caso de uso):
    /// 1) datos del artículo (acá se chequea el RowVersion) y baja de los códigos que no volvieron;
    /// 2) modifica los códigos con Id e inserta los nuevos.
    /// Son dos pasos porque SQL valida UX_ArticuloCodigo_Codigo sentencia por sentencia: quitar un código y volver
    /// a cargarlo como nuevo en un solo paso puede insertarlo antes de dar de baja el viejo.
    /// </summary>
    public async Task<Result> UpdateAsync(int userId, Articulo articulo, IReadOnlyList<ArticuloCodigo> codigos, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var row = await dbContext.Articulo
            .Include(a => a.ArticuloCodigo.Where(c => !c.IsDeleted))
            .FirstOrDefaultAsync(a => a.Id == articulo.Id && !a.IsDeleted, ct);

        if (row is null)
            return Result.Failure(Errors.Articulos.NoEncontrado);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio la UI.
        dbContext.Entry(row).Property(a => a.RowVersion).OriginalValue = articulo.RowVersion;

        // Paso 1. La auditoría cambia siempre: así el UPDATE del artículo sale siempre y chequea la versión.
        CopiarArticulo(articulo, row);
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = ahoraUtc;

        var codigosQueVuelven = codigos.Where(c => c.Id > 0).Select(c => c.Id).ToHashSet();
        foreach (var existente in row.ArticuloCodigo.Where(c => !codigosQueVuelven.Contains(c.Id)))
        {
            existente.IsDeleted = true;
            existente.DeletedUserId = userId;
            existente.DeletedDateUtc = ahoraUtc;
        }

        if (await GuardarAsync(ct) is { } errorPaso1)
            return Result.Failure(errorPaso1);

        // Paso 2. La pertenencia de cada Id ya la validó el caso de uso, y el RowVersion garantiza que no cambió.
        var codigosActuales = row.ArticuloCodigo.Where(c => !c.IsDeleted).ToDictionary(c => c.Id);
        foreach (var codigo in codigos)
        {
            if (codigo.Id > 0)
            {
                var existente = codigosActuales[codigo.Id];
                CopiarCodigo(codigo, existente);

                // Auditoría solo si algo cambió de verdad.
                if (dbContext.Entry(existente).State == EntityState.Modified)
                {
                    existente.UpdatedUserId = userId;
                    existente.UpdatedDateUtc = ahoraUtc;
                }
            }
            else
            {
                row.ArticuloCodigo.Add(NuevoCodigo(codigo, userId, ahoraUtc));
            }
        }

        return await GuardarAsync(ct) is { } errorPaso2 ? Result.Failure(errorPaso2) : Result.Success();
    }

    /// <summary>
    /// Baja lógica con ExecuteUpdate (sin cargar filas). ExecuteUpdate NO chequea el token de concurrencia:
    /// la versión va a mano en el Where, y 0 filas afectadas significa que otro usuario lo modificó.
    /// </summary>
    public async Task<Result> SoftDeleteAsync(int userId, int articuloId, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var filas = await dbContext.Articulo
            .Where(a => a.Id == articuloId && !a.IsDeleted && a.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.IsDeleted, true)
                .SetProperty(a => a.DeletedUserId, userId)
                .SetProperty(a => a.DeletedDateUtc, ahoraUtc), ct);

        if (filas == 0)
            return Result.Failure(Errors.Generales.RegistroModificado);

        // Libera los códigos: el índice único solo cuenta los vigentes, así otro artículo los puede usar.
        await dbContext.ArticuloCodigo
            .Where(c => c.ArticuloId == articuloId && !c.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.IsDeleted, true)
                .SetProperty(c => c.DeletedUserId, userId)
                .SetProperty(c => c.DeletedDateUtc, ahoraUtc), ct);

        return Result.Success();
    }

    // Traduce a errores del catálogo los fallos esperables al guardar. Lo demás sigue como excepción (500).
    private async Task<AppError?> GuardarAsync(CancellationToken ct)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Va primero: hereda de DbUpdateException.
            return Errors.Generales.RegistroModificado;
        }
        catch (DbUpdateException ex) when (ErrorPorIndiceUnico(ex) is { } error)
        {
            return error;
        }
    }

    private static AppError? ErrorPorIndiceUnico(DbUpdateException ex)
    {
        if (ex.InnerException is not SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql)
            return null;

        if (sql.Message.Contains(IndiceUnicoCodigoBarras))
            return Errors.Articulos.CodigosBarrasEnUso;

        if (sql.Message.Contains(IndiceUnicoCodigo))
            return Errors.Articulos.CodigoDuplicado;

        return null;
    }

    private static void CopiarArticulo(Articulo origen, Models.Articulo destino)
    {
        destino.Codigo = origen.Codigo;
        destino.Descripcion = origen.Descripcion;
        destino.ArticuloTipoId = origen.ArticuloTipoId;
        destino.UnidadMedidaId = origen.UnidadMedidaId;
        destino.ControlaStock = origen.ControlaStock;
        destino.AlicuotaIVAId = origen.AlicuotaIVAId;
        destino.TratamientoIVA = origen.TratamientoIVA;
        destino.Activo = origen.Activo;
    }

    // Filas nuevas para el alta y la modificación: los datos salen de CopiarCodigo, la auditoría de alta va acá.
    private static Models.ArticuloCodigo NuevoCodigo(ArticuloCodigo origen, int userId, DateTime ahoraUtc)
    {
        var nuevo = new Models.ArticuloCodigo { CreateUserId = userId, CreatedDateUtc = ahoraUtc };
        CopiarCodigo(origen, nuevo);
        return nuevo;
    }

    private static void CopiarCodigo(ArticuloCodigo origen, Models.ArticuloCodigo destino)
    {
        destino.Codigo = origen.Codigo;
        destino.EsInterno = origen.EsInterno;
        destino.Activo = origen.Activo;
    }
}
