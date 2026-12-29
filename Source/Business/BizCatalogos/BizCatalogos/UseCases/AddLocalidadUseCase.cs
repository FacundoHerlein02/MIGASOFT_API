using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Alta de una localidad. El nombre no se repite dentro de la provincia.</summary>
public class AddLocalidadUseCase(ILocalidadRepository localidadRepository)
{
    private const string CampoProvincia = "la provincia";

    public async Task<Result<Localidad>> ExecuteAsync(AltaLocalidadCommand comando, CancellationToken ct)
    {
        var localidad = new Localidad
        {
            ProvinciaId = comando.ProvinciaId,
            Nombre = comando.Nombre.Trim(),
            Activo = true,
            CreateUserId = comando.UserId
        };

        if (!await localidadRepository.ExisteProvinciaAsync(localidad.ProvinciaId, ct))
            return Result<Localidad>.Failure(Errors.Catalogos.ReferenciaInexistente(CampoProvincia, localidad.ProvinciaId));

        if (await localidadRepository.ExisteNombreAsync(localidad.ProvinciaId, localidad.Nombre, excluirId: null, ct))
            return Result<Localidad>.Failure(Errors.Catalogos.LocalidadDuplicada);

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        return await localidadRepository.AddAsync(localidad, ct);
    }
}
