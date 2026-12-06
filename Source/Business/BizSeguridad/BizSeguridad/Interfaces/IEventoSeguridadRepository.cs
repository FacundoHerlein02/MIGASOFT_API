using BizSeguridad.Domain;

namespace BizSeguridad.Interfaces;

/// <summary>Bitácora de seguridad: solo inserción, dentro de la transacción de quien la escribe.</summary>
public interface IEventoSeguridadRepository
{
    Task RegistrarAsync(EventoSeguridad evento, CancellationToken ct);
}
