using BizClientes.Entities;
using BizCore.Interfaces;
using BizCore.Results;
using BizCore.Validations;

namespace BizClientes.UseCases
{
    public class AddClienteUseCase(IGenericRepository<Cliente> _repository,TimeProvider _timeProvider)
    {
        public async Task<Result<Cliente>> ExecuteAsync(Cliente cliente, CancellationToken ct)
        {
            if (cliente.CreateUserId <= 0)
                return Result<Cliente>.Failure(Errors.Clientes.UsuarioRequerido);

            cliente.Codigo = cliente.Codigo.Trim();
            cliente.CUIT = Cuit.Normalizar(cliente.CUIT);
            cliente.CreatedDateUtc = _timeProvider.GetUtcNow().UtcDateTime;

            return await _repository.AddAsync(cliente, ct);
        }
    }
}
