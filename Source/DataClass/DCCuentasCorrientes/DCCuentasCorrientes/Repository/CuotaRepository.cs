using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;
using DCCore.Persistence.Generated;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCuentasCorrientes.Repository;

public class CuotaRepository(AppDbContext dbContext, TimeProvider timeProvider) : ICuotaRepository
{
    public async Task AddAsync(int userId, int comprobanteId, IReadOnlyList<Cuota> cuotas, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        dbContext.ComprobanteVencimiento.AddRange(cuotas.Select(c => new Models.ComprobanteVencimiento
        {
            ComprobanteId = comprobanteId,
            NumeroCuota = c.Numero,
            FechaVencimiento = c.FechaVencimiento,
            Importe = c.Importe,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        }));
        await dbContext.SaveChangesAsync(ct);
    }
}
