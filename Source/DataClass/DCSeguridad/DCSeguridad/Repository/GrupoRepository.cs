using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCSeguridad.Repository;

public class GrupoRepository(AppDbContext dbContext, TimeProvider timeProvider) : IGrupoRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_Grupo_Codigo"] = Errors.Seguridad.GrupoCodigoEnUso,
        ["UX_Grupo_Nombre"] = Errors.Seguridad.GrupoNombreEnUso
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<int>> AddAsync(AltaGrupoCommand alta, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var model = new Models.Grupo
        {
            Codigo = alta.Codigo.Trim(),
            Nombre = alta.Nombre.Trim(),
            Descripcion = Normalizar(alta.Descripcion),
            Activo = true,
            CreateUserId = alta.UserId,
            CreatedDateUtc = ahoraUtc
        };
        foreach (var permisoId in alta.PermisoIds)
            model.GrupoPermiso.Add(NuevoPermiso(permisoId, alta.UserId, ahoraUtc));

        dbContext.Grupo.Add(model);
        return await PersistenciaSeguridad.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<int>.Failure(error)
            : Result<int>.Success(model.Id);
    }

    public async Task<Result> UpdateAsync(ModificacionGrupoCommand modificacion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var userId = modificacion.UserId;

        var row = await dbContext.Grupo
            .Include(g => g.GrupoPermiso.Where(p => !p.IsDeleted))
            .FirstOrDefaultAsync(g => g.Id == modificacion.Id && !g.IsDeleted, ct);

        if (row is null)
            return Result.Failure(Errors.Generales.RegistroModificado);

        dbContext.Entry(row).Property(g => g.RowVersion).OriginalValue = modificacion.RowVersion;

        // El código no cambia nunca: los scripts lo referencian. La auditoría cambia siempre y fuerza el chequeo de versión.
        row.Nombre = modificacion.Nombre.Trim();
        row.Descripcion = Normalizar(modificacion.Descripcion);
        row.Activo = modificacion.Activo;
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = ahoraUtc;

        var permisos = modificacion.PermisoIds.ToHashSet();
        foreach (var otorgado in row.GrupoPermiso.Where(p => !permisos.Contains(p.PermisoId)))
        {
            otorgado.IsDeleted = true;
            otorgado.DeletedUserId = userId;
            otorgado.DeletedDateUtc = ahoraUtc;
        }
        foreach (var permisoId in permisos.Except(row.GrupoPermiso.Select(p => p.PermisoId)).ToList())
            row.GrupoPermiso.Add(NuevoPermiso(permisoId, userId, ahoraUtc));

        return await PersistenciaSeguridad.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result.Failure(error)
            : Result.Success();
    }

    /// <summary>ExecuteUpdate NO chequea el token de concurrencia: la versión va en el Where y 0 filas es un choque.</summary>
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await dbContext.Grupo
            .Where(g => g.Id == id && !g.IsDeleted && g.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(g => g.IsDeleted, true)
                .SetProperty(g => g.DeletedUserId, userId)
                .SetProperty(g => g.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    public async Task<Result<GrupoDetalle>> GetDetalleAsync(int id, CancellationToken ct)
    {
        var detalle = await dbContext.Grupo
            .AsNoTracking()
            .Where(g => g.Id == id && !g.IsDeleted)
            .Select(g => new GrupoDetalle(
                g.Id,
                g.Codigo,
                g.Nombre,
                g.Descripcion,
                g.Activo,
                g.GrupoPermiso
                    .Where(gp => !gp.IsDeleted && !gp.Permiso.IsDeleted)
                    .OrderBy(gp => gp.Permiso.Modulo).ThenBy(gp => gp.Permiso.Codigo)
                    .Select(gp => new PermisoItem(gp.PermisoId, gp.Permiso.Codigo, gp.Permiso.Descripcion, gp.Permiso.Modulo))
                    .ToList(),
                g.UsuarioGrupo.Count(ug => !ug.IsDeleted && !ug.Usuario.IsDeleted),
                g.RowVersion))
            .FirstOrDefaultAsync(ct);

        return detalle is null
            ? Result<GrupoDetalle>.Failure(Errors.Seguridad.GrupoNoEncontrado)
            : Result<GrupoDetalle>.Success(detalle);
    }

    public async Task<IReadOnlyList<GrupoResumen>> GetAllAsync(CancellationToken ct) =>
        await dbContext.Grupo
            .AsNoTracking()
            .Where(g => !g.IsDeleted)
            .OrderBy(g => g.Nombre)
            .Select(g => new GrupoResumen(g.Id, g.Codigo, g.Nombre, g.Activo,
                g.UsuarioGrupo.Count(ug => !ug.IsDeleted && !ug.Usuario.IsDeleted)))
            .ToListAsync(ct);

    public async Task<int?> GetIdPorCodigoAsync(string codigo, CancellationToken ct) =>
        await dbContext.Grupo
            .Where(g => g.Codigo == codigo && !g.IsDeleted)
            .Select(g => (int?)g.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<int>> BuscarInexistentesAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
            return [];

        var existentes = await dbContext.Grupo
            .Where(g => ids.Contains(g.Id) && !g.IsDeleted)
            .Select(g => g.Id)
            .ToListAsync(ct);
        return [.. ids.Except(existentes).Order()];
    }

    private static string? Normalizar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static Models.GrupoPermiso NuevoPermiso(int permisoId, int userId, DateTime ahoraUtc) => new()
    {
        PermisoId = permisoId,
        CreateUserId = userId,
        CreatedDateUtc = ahoraUtc
    };
}
