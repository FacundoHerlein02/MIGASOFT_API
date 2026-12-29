using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Modificación de una sucursal. El prefijo es parte del número de sus documentos: desde que emitió el primero, no cambia.
/// </summary>
public class UpdateSucursalUseCase(ISucursalRepository sucursalRepository, ValidadorSucursal validador)
{
    public async Task<Result<Sucursal>> ExecuteAsync(ModificacionSucursalCommand comando, CancellationToken ct)
    {
        var actual = await sucursalRepository.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var sucursal = new Sucursal
        {
            Id = comando.Id,
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            Prefijo = comando.Prefijo.Trim(),
            UpdatedUserId = comando.UserId
        };

        var notificacion = await validador.ValidarUnicosAsync(sucursal, comando.Id, ct);
        if (sucursal.Prefijo != actual.Value!.Prefijo && await sucursalRepository.TieneNumeracionAsync(comando.Id, ct))
            notificacion.Agregar(Errors.Catalogos.SucursalPrefijoUsado);

        return notificacion.TieneErrores
            ? notificacion.ToFailure<Sucursal>()
            : await sucursalRepository.UpdateAsync(sucursal, ct);
    }
}
