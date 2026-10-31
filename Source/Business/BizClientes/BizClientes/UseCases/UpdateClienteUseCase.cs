using BizClientes.Entities;
using BizCore.Interfaces;
using BizCore.Results;
using System;
using System.Collections.Generic;
using System.Text;
namespace BizClientes.UseCases
{
    public class UpdateClienteUseCase(IGenericRepository<Cliente> _repository, TimeProvider _timeProvider)
    { 
        public async Task<Result<Cliente>> ExecuteAsync(Cliente cliente, CancellationToken ct)
        {
            if (cliente.UpdatedUserId <= 0)
                return Result<Cliente>.Failure(Errors.Clientes.UsuarioRequerido);

            cliente.UpdatedDateUtc = _timeProvider.GetUtcNow().UtcDateTime;

            return await _repository.UpdateAsync(cliente, ct);
        }
    }
}
