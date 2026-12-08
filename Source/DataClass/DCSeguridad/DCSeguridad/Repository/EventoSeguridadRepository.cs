using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using DCCore.Persistence.Generated;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCSeguridad.Repository;

public class EventoSeguridadRepository(AppDbContext dbContext, TimeProvider timeProvider) : IEventoSeguridadRepository
{
    public async Task RegistrarAsync(EventoSeguridad evento, CancellationToken ct)
    {
        dbContext.UsuarioEventoSeguridad.Add(new Models.UsuarioEventoSeguridad
        {
            UsuarioId = evento.UsuarioId,
            Tipo = evento.Tipo,
            ActorUserId = evento.ActorUserId,
            Detalle = evento.Detalle,
            Ip = evento.Ip,
            EventoDateUtc = timeProvider.GetUtcNow().UtcDateTime
        });
        await dbContext.SaveChangesAsync(ct);
    }
}
