using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.Interfaces;

namespace BizEnvases.UseCases;

/// <summary>Alta de un envase. El código es único entre los envases vigentes.</summary>
public class AddEnvaseUseCase(IGenericRepository<Envase> envaseRepository, IReferenciasEnvase referencias)
{
    public async Task<Result<Envase>> ExecuteAsync(AltaEnvaseCommand comando, CancellationToken ct)
    {
        // Normaliza antes de buscar duplicados, para comparar igual que lo guardado.
        var envase = new Envase
        {
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            CreateUserId = comando.UserId
        };

        if (await referencias.ExisteCodigoAsync(envase.Codigo, excluirEnvaseId: null, ct))
            return Result<Envase>.Failure(Errors.Envases.CodigoDuplicado);

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        return await envaseRepository.AddAsync(envase, ct);
    }
}
