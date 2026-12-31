using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Modificación del nombre y del estado de una localidad. La provincia no cambia: mudaría en silencio las direcciones de
/// los clientes que ya la usan.
/// </summary>
public class UpdateLocalidadUseCase(ILocalidadRepository localidadRepository)
{
    public async Task<Result<Localidad>> ExecuteAsync(ModificacionLocalidadCommand comando, CancellationToken ct)
    {
        var actual = await localidadRepository.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var localidad = new Localidad
        {
            Id = comando.Id,
            ProvinciaId = actual.Value!.ProvinciaId,
            Nombre = comando.Nombre.Trim(),
            Activo = comando.Activo,
            UpdatedUserId = comando.UserId,
            RowVersion = comando.RowVersion
        };

        return await localidadRepository.ExisteNombreAsync(localidad.ProvinciaId, localidad.Nombre, localidad.Id, ct)
            ? Result<Localidad>.Failure(Errors.Catalogos.LocalidadDuplicada)
            : await localidadRepository.UpdateAsync(localidad, ct);
    }
}
