using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using DCCore.Persistence.Generated;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCuentasCorrientes.Repository;

public class ClienteCuentaCorrienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    : IClienteCuentaCorrienteRepository
{
    public async Task<Result<ClienteCuentaCorriente>> AddAsync(
        int userId, ClienteCuentaCorriente cuentaCorriente, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var model = new Models.ClienteCuentaCorriente
        {
            ClienteId = cuentaCorriente.ClienteId,
            MonedaId = cuentaCorriente.MonedaId,
            LimiteCredito = cuentaCorriente.LimiteCredito,
            Observaciones = cuentaCorriente.Observaciones,
            Activo = cuentaCorriente.Activo,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        };

        dbContext.ClienteCuentaCorriente.Add(model);
        await dbContext.SaveChangesAsync(ct);

        cuentaCorriente.Id = model.Id;
        await dbContext.SaveChangesAsync(ct);

        cuentaCorriente.Id = model.Id;
        cuentaCorriente.CreateUserId = userId;
        cuentaCorriente.CreatedDateUtc = ahoraUtc;
        return Result<ClienteCuentaCorriente>.Success(cuentaCorriente);
    }
}
