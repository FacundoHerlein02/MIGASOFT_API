using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCSeguridad.Repository;

public class SesionRepository(AppDbContext dbContext, TimeProvider timeProvider) : ISesionRepository
{
    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<DatosIngreso?> GetDatosIngresoAsync(string nombreUsuario, CancellationToken ct) =>
        await dbContext.Usuario
            .AsNoTracking()
            .Where(u => u.NombreUsuario == nombreUsuario && !u.IsDeleted)
            .Select(u => new DatosIngreso(u.Id, u.ClaveHash, u.Activo, u.BloqueadoHastaDateUtc, u.SecurityStamp))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> RegistrarIngresoFallidoAsync(
        int usuarioId, int intentosMaximos, DateTime bloqueadoHastaUtc, CancellationToken ct)
    {
        // Sin sp_getapplock a propósito: pondría en fila todos los logins. Cada UPDATE es atómico por sí solo, y el
        // segundo solo afecta la fila si el contador llegó al máximo: con dos intentos a la vez, uno solo bloquea.
        // SISTEMA no se modifica nunca: sus intentos solo quedan en la bitácora.
        await dbContext.Usuario
            .Where(u => u.Id == usuarioId && !u.EsSistema)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IntentosFallidos, u => u.IntentosFallidos + 1), ct);

        var bloqueados = await dbContext.Usuario
            .Where(u => u.Id == usuarioId && !u.EsSistema && u.IntentosFallidos >= intentosMaximos)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.IntentosFallidos, 0)
                .SetProperty(u => u.BloqueadoHastaDateUtc, bloqueadoHastaUtc), ct);
        return bloqueados > 0;
    }

    public async Task<bool> RegistrarIngresoAsync(
        int usuarioId, string? claveHashNueva, Guid securityStampLeido, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        // Condicionado a lo que se leyó antes de verificar la clave: si en el medio otra operación cambió la clave o
        // cerró las sesiones (stamp nuevo), o intentos en paralelo lo bloquearon, este ingreso no vale.
        var filas = await dbContext.Usuario
            .Where(u => u.Id == usuarioId && u.SecurityStamp == securityStampLeido
                && (u.BloqueadoHastaDateUtc == null || u.BloqueadoHastaDateUtc <= ahoraUtc))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.IntentosFallidos, 0)
                .SetProperty(u => u.BloqueadoHastaDateUtc, (DateTime?)null)
                .SetProperty(u => u.UltimoIngresoDateUtc, ahoraUtc)
                .SetProperty(u => u.ClaveHash, u => claveHashNueva ?? u.ClaveHash), ct);
        return filas > 0;
    }

    public async Task AbrirAsync(AperturaSesionCommand apertura, CancellationToken ct)
    {
        dbContext.UsuarioSesion.Add(new Models.UsuarioSesion
        {
            UsuarioId = apertura.UsuarioId,
            FamiliaId = apertura.SesionId,
            RefreshTokenHash = apertura.RefreshTokenHash,
            CreatedDateUtc = AhoraUtc,
            ExpiraDateUtc = apertura.ExpiraUtc,
            Ip = apertura.Ip,
            Cliente = apertura.Cliente
        });
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<SesionVigente?> GetVigenteAsync(Guid sesionId, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;

        // Una sola consulta por request: sesión, usuario y sus permisos. La sesión vigente es el último token de la
        // familia: sin usar (no se rotó), sin revocar y sin pasar el tope.
        var fila = await dbContext.UsuarioSesion
            .AsNoTracking()
            .Where(s => s.FamiliaId == sesionId && s.UsadoDateUtc == null && s.RevocadoDateUtc == null
                && s.ExpiraDateUtc > ahoraUtc && s.Usuario.Activo && !s.Usuario.IsDeleted)
            .Select(s => new
            {
                s.UsuarioId,
                s.Usuario.NombreUsuario,
                s.Usuario.Nombre,
                s.Usuario.Apellido,
                s.Usuario.SecurityStamp,
                s.Usuario.DebeCambiarClave,
                s.ExpiraDateUtc,
                // Mismo criterio que UsuarioRepository.GetPermisosAsync: grupos activos y vigentes, permiso vigente y activo.
                Permisos = dbContext.Permiso
                    .Where(p => !p.IsDeleted && p.Activo)
                    .Select(p => new
                    {
                        p.Codigo,
                        OtorgadoPorGrupo = p.GrupoPermiso.Any(gp => !gp.IsDeleted && gp.Grupo.Activo && !gp.Grupo.IsDeleted
                            && gp.Grupo.UsuarioGrupo.Any(ug => ug.UsuarioId == s.UsuarioId && !ug.IsDeleted)),
                        Excepcion = p.UsuarioPermiso
                            .Where(up => up.UsuarioId == s.UsuarioId && !up.IsDeleted)
                            .Select(up => (bool?)up.Permitido)
                            .FirstOrDefault()
                    })
                    .Where(p => p.OtorgadoPorGrupo || p.Excepcion != null)
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (fila is null)
            return null;

        // El permiso efectivo lo decide solo ReglasPermisos: no se repite en SQL.
        var permisos = fila.Permisos
            .Where(p => ReglasPermisos.EsEfectivo(p.OtorgadoPorGrupo, p.Excepcion))
            .Select(p => p.Codigo)
            .Order()
            .ToList();

        // SQL guarda la fecha sin zona: se marca UTC para que el token y el JSON no la tomen como hora local.
        return new SesionVigente(sesionId, fila.UsuarioId, fila.NombreUsuario, fila.Nombre, fila.Apellido,
            fila.SecurityStamp, fila.DebeCambiarClave, DateTime.SpecifyKind(fila.ExpiraDateUtc, DateTimeKind.Utc), permisos);
    }

    public async Task<DatosRenovacion?> GetDatosRenovacionAsync(byte[] refreshTokenHash, CancellationToken ct) =>
        await dbContext.UsuarioSesion
            .AsNoTracking()
            .Where(s => s.RefreshTokenHash == refreshTokenHash)
            .Select(s => new DatosRenovacion(s.FamiliaId, s.UsuarioId, s.UsadoDateUtc != null, s.Cliente))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> RotarAsync(RotacionSesionCommand rotacion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        await using var transaccion = await dbContext.Database.BeginTransactionAsync(ct);

        // UPDATE atómico: si dos renovaciones llegan con el mismo token, la segunda espera a la primera y encuentra el
        // token ya usado (0 filas). Las condiciones de vigencia van acá y no solo en la lectura previa: si no, una
        // renovación que corre junto a un logout reviviría la sesión recién cerrada.
        var usados = await dbContext.UsuarioSesion
            .Where(s => s.RefreshTokenHash == rotacion.RefreshTokenHashAnterior && s.UsadoDateUtc == null
                && s.RevocadoDateUtc == null && s.ExpiraDateUtc > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsadoDateUtc, ahoraUtc), ct);
        if (usados == 0)
            return false;

        dbContext.UsuarioSesion.Add(new Models.UsuarioSesion
        {
            UsuarioId = rotacion.UsuarioId,
            FamiliaId = rotacion.SesionId,
            RefreshTokenHash = rotacion.RefreshTokenHashNuevo,
            CreatedDateUtc = ahoraUtc,
            ExpiraDateUtc = rotacion.ExpiraUtc,
            Ip = rotacion.Ip,
            Cliente = rotacion.Cliente
        });
        await dbContext.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return true;
    }

    public async Task RevocarAsync(Guid sesionId, string motivo, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        // Solo el token vigente de la familia: los usados ya no sirven y quedan como estaban.
        await dbContext.UsuarioSesion
            .Where(s => s.FamiliaId == sesionId && s.UsadoDateUtc == null && s.RevocadoDateUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RevocadoDateUtc, ahoraUtc)
                .SetProperty(x => x.MotivoRevocacion, motivo), ct);
    }
}
