using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCSeguridad.Repository;

public class UsuarioRepository(AppDbContext dbContext, TimeProvider timeProvider) : IUsuarioRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_Usuario_NombreUsuario"] = Errors.Seguridad.NombreUsuarioEnUso,
        ["UX_Usuario_Email"] = Errors.Seguridad.EmailEnUso
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<int>> AddAsync(AltaUsuarioCommand alta, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var model = new Models.Usuario
        {
            NombreUsuario = alta.NombreUsuario.Trim(),
            Nombre = alta.Nombre.Trim(),
            Apellido = alta.Apellido.Trim(),
            Email = Normalizar(alta.Email),
            // Nace sin clave: la primera que reciba es temporal y la tiene que cambiar al ingresar.
            DebeCambiarClave = true,
            SecurityStamp = Guid.NewGuid(),
            Activo = true,
            CreateUserId = alta.UserId,
            CreatedDateUtc = ahoraUtc
        };
        foreach (var grupoId in alta.GrupoIds)
            model.UsuarioGrupoUsuario.Add(NuevoGrupo(grupoId, alta.UserId, ahoraUtc));
        foreach (var excepcion in alta.Excepciones)
            model.UsuarioPermisoUsuario.Add(NuevaExcepcion(excepcion, alta.UserId, ahoraUtc));

        dbContext.Usuario.Add(model);
        return await PersistenciaSeguridad.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<int>.Failure(error)
            : Result<int>.Success(model.Id);
    }

    public async Task<Result> UpdateAsync(ModificacionUsuarioCommand modificacion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var userId = modificacion.UserId;

        var row = await dbContext.Usuario
            .Include(u => u.UsuarioGrupoUsuario.Where(g => !g.IsDeleted))
            .Include(u => u.UsuarioPermisoUsuario.Where(p => !p.IsDeleted))
            .FirstOrDefaultAsync(u => u.Id == modificacion.Id && !u.IsDeleted, ct);

        // El caso de uso ya vio que existía: si ahora no está, otro usuario lo dio de baja en el medio.
        if (row is null)
            return Result.Failure(Errors.Generales.RegistroModificado);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio la UI.
        dbContext.Entry(row).Property(u => u.RowVersion).OriginalValue = modificacion.RowVersion;

        // La auditoría de la raíz cambia siempre: así el UPDATE sale aunque solo cambien los accesos, y chequea la versión.
        row.NombreUsuario = modificacion.NombreUsuario.Trim();
        row.Nombre = modificacion.Nombre.Trim();
        row.Apellido = modificacion.Apellido.Trim();
        row.Email = Normalizar(modificacion.Email);
        row.Activo = modificacion.Activo;
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = ahoraUtc;

        // Grupos: los que no vienen se dan de baja, los nuevos se insertan.
        var grupos = modificacion.GrupoIds.ToHashSet();
        foreach (var asignado in row.UsuarioGrupoUsuario.Where(g => !grupos.Contains(g.GrupoId)))
            DarDeBaja(asignado, userId, ahoraUtc);
        foreach (var grupoId in grupos.Except(row.UsuarioGrupoUsuario.Select(g => g.GrupoId)).ToList())
            row.UsuarioGrupoUsuario.Add(NuevoGrupo(grupoId, userId, ahoraUtc));

        // Excepciones: las que no vienen se dan de baja; pasar de permitir a denegar es modificar la misma fila.
        var excepciones = modificacion.Excepciones.ToDictionary(e => e.PermisoId);
        foreach (var asignada in row.UsuarioPermisoUsuario.ToList())
        {
            if (!excepciones.TryGetValue(asignada.PermisoId, out var nueva))
            {
                asignada.IsDeleted = true;
                asignada.DeletedUserId = userId;
                asignada.DeletedDateUtc = ahoraUtc;
            }
            else if (asignada.Permitido != nueva.Permitido)
            {
                asignada.Permitido = nueva.Permitido;
                asignada.UpdatedUserId = userId;
                asignada.UpdatedDateUtc = ahoraUtc;
            }
        }
        var yaAsignados = row.UsuarioPermisoUsuario.Select(p => p.PermisoId).ToHashSet();
        foreach (var nueva in modificacion.Excepciones.Where(e => !yaAsignados.Contains(e.PermisoId)))
            row.UsuarioPermisoUsuario.Add(NuevaExcepcion(nueva, userId, ahoraUtc));

        // Un solo SaveChanges alcanza: nunca se da de baja y se inserta la misma clave de un índice único filtrado.
        return await PersistenciaSeguridad.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result.Failure(error)
            : Result.Success();
    }

    /// <summary>ExecuteUpdate NO chequea el token de concurrencia: la versión va en el Where y 0 filas es un choque.</summary>
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await dbContext.Usuario
            .Where(u => u.Id == id && !u.IsDeleted && u.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.IsDeleted, true)
                .SetProperty(u => u.DeletedUserId, userId)
                .SetProperty(u => u.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    public async Task InvalidarSesionesAsync(int usuarioId, Guid? salvoSesionId, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var stampNuevo = Guid.NewGuid();

        await dbContext.Usuario
            .Where(u => u.Id == usuarioId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.SecurityStamp, stampNuevo), ct);

        await dbContext.UsuarioSesion
            .Where(s => s.UsuarioId == usuarioId && s.UsadoDateUtc == null && s.RevocadoDateUtc == null
                && (salvoSesionId == null || s.FamiliaId != salvoSesionId.Value))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RevocadoDateUtc, ahoraUtc)
                .SetProperty(x => x.MotivoRevocacion, MotivosRevocacion.Seguridad), ct);
    }

    public async Task<bool> GuardarClaveAsync(GuardadoClaveCommand guardado, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var stampLeido = guardado.SecurityStampLeido;
        var filas = await dbContext.Usuario
            .Where(u => u.Id == guardado.UsuarioId && !u.IsDeleted && (stampLeido == null || u.SecurityStamp == stampLeido))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.ClaveHash, guardado.ClaveHash)
                .SetProperty(u => u.DebeCambiarClave, guardado.DebeCambiarClave)
                .SetProperty(u => u.IntentosFallidos, 0)
                .SetProperty(u => u.BloqueadoHastaDateUtc, (DateTime?)null)
                .SetProperty(u => u.UpdatedUserId, (int?)guardado.ActorUserId)
                .SetProperty(u => u.UpdatedDateUtc, (DateTime?)ahoraUtc), ct);
        return filas > 0;
    }

    public async Task<Result<UsuarioDetalle>> GetDetalleAsync(int id, CancellationToken ct)
    {
        var detalle = await dbContext.Usuario
            .AsNoTracking()
            .Where(u => u.Id == id && !u.IsDeleted)
            .Select(u => new UsuarioDetalle(
                u.Id,
                u.NombreUsuario,
                u.Nombre,
                u.Apellido,
                u.Email,
                u.Activo,
                u.EsSistema,
                u.ClaveHash != null,
                u.DebeCambiarClave,
                u.BloqueadoHastaDateUtc,
                u.UltimoIngresoDateUtc,
                u.UsuarioGrupoUsuario
                    .Where(g => !g.IsDeleted && !g.Grupo.IsDeleted)
                    .OrderBy(g => g.Grupo.Nombre)
                    .Select(g => new GrupoAsignado(g.GrupoId, g.Grupo.Codigo, g.Grupo.Nombre))
                    .ToList(),
                u.UsuarioPermisoUsuario
                    .Where(p => !p.IsDeleted && !p.Permiso.IsDeleted)
                    .OrderBy(p => p.Permiso.Codigo)
                    .Select(p => new ExcepcionAsignada(p.PermisoId, p.Permiso.Codigo, p.Permiso.Descripcion, p.Permitido))
                    .ToList(),
                u.RowVersion))
            .FirstOrDefaultAsync(ct);

        return detalle is null
            ? Result<UsuarioDetalle>.Failure(Errors.Seguridad.UsuarioNoEncontrado)
            : Result<UsuarioDetalle>.Success(detalle);
    }

    public async Task<IReadOnlyList<UsuarioResumen>> BrowseAsync(string texto, int limite, CancellationToken ct) =>
        await dbContext.Usuario
            .AsNoTracking()
            .Where(u => !u.IsDeleted && !u.EsSistema
                && (u.NombreUsuario.Contains(texto) || u.Nombre.Contains(texto) || u.Apellido.Contains(texto)))
            .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre)
            .Take(limite)
            .Select(u => new UsuarioResumen(u.Id, u.NombreUsuario, u.Nombre, u.Apellido, u.Activo))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PermisoUsuario>> GetPermisosAsync(int id, CancellationToken ct) =>
        await dbContext.Permiso
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Activo)
            .OrderBy(p => p.Modulo).ThenBy(p => p.Codigo)
            .Select(p => new PermisoUsuario(
                p.Id,
                p.Codigo,
                p.Descripcion,
                p.Modulo,
                // Solo cuentan los grupos activos y vigentes del usuario.
                p.GrupoPermiso
                    .Where(gp => !gp.IsDeleted && gp.Grupo.Activo && !gp.Grupo.IsDeleted
                        && gp.Grupo.UsuarioGrupo.Any(ug => ug.UsuarioId == id && !ug.IsDeleted))
                    .OrderBy(gp => gp.Grupo.Nombre)
                    .Select(gp => gp.Grupo.Nombre)
                    .ToList(),
                p.UsuarioPermiso
                    .Where(up => up.UsuarioId == id && !up.IsDeleted)
                    .Select(up => (bool?)up.Permitido)
                    .FirstOrDefault()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AccesoPermiso>> GetAccesosAsync(string codigoPermiso, CancellationToken ct)
    {
        // Mismo criterio que GetPermisosAsync: grupos activos y vigentes, permiso vigente y activo.
        var accesos = await dbContext.Usuario
            .AsNoTracking()
            .Where(u => !u.IsDeleted && u.Activo && !u.EsSistema)
            .Select(u => new
            {
                u.Id,
                OtorgadoPorGrupo = u.UsuarioGrupoUsuario.Any(ug => !ug.IsDeleted && ug.Grupo.Activo && !ug.Grupo.IsDeleted
                    && ug.Grupo.GrupoPermiso.Any(gp => !gp.IsDeleted
                        && gp.Permiso.Codigo == codigoPermiso && !gp.Permiso.IsDeleted && gp.Permiso.Activo)),
                Excepcion = u.UsuarioPermisoUsuario
                    .Where(up => !up.IsDeleted && up.Permiso.Codigo == codigoPermiso && !up.Permiso.IsDeleted && up.Permiso.Activo)
                    .Select(up => (bool?)up.Permitido)
                    .FirstOrDefault()
            })
            .Where(a => a.OtorgadoPorGrupo || a.Excepcion != null)
            .ToListAsync(ct);

        return [.. accesos.Select(a => new AccesoPermiso(a.Id, a.OtorgadoPorGrupo, a.Excepcion))];
    }

    private static string? Normalizar(string? email) => string.IsNullOrWhiteSpace(email) ? null : email.Trim();

    private static Models.UsuarioGrupo NuevoGrupo(int grupoId, int userId, DateTime ahoraUtc) => new()
    {
        GrupoId = grupoId,
        CreateUserId = userId,
        CreatedDateUtc = ahoraUtc
    };

    private static Models.UsuarioPermiso NuevaExcepcion(ExcepcionPermiso excepcion, int userId, DateTime ahoraUtc) => new()
    {
        PermisoId = excepcion.PermisoId,
        Permitido = excepcion.Permitido,
        CreateUserId = userId,
        CreatedDateUtc = ahoraUtc
    };

    private static void DarDeBaja(Models.UsuarioGrupo asignado, int userId, DateTime ahoraUtc)
    {
        asignado.IsDeleted = true;
        asignado.DeletedUserId = userId;
        asignado.DeletedDateUtc = ahoraUtc;
    }
}
