using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Alta de una sucursal. Sus series de numeración se crean solas con el primer documento que emita.</summary>
public class AddSucursalUseCase(ISucursalRepository sucursalRepository, ValidadorSucursal validador)
{
    public async Task<Result<Sucursal>> ExecuteAsync(AltaSucursalCommand comando, CancellationToken ct)
    {
        // Normaliza antes de buscar duplicados, para comparar igual que lo guardado.
        var sucursal = new Sucursal
        {
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            Prefijo = comando.Prefijo.Trim(),
            PuntoVentaId = comando.PuntoVentaId,
            ClienteConsumidorFinalId = comando.ClienteConsumidorFinalId,
            CreateUserId = comando.UserId
        };

        var notificacion = await validador.ValidarAsync(sucursal, actual: null, ct);

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        return notificacion.TieneErrores
            ? notificacion.ToFailure<Sucursal>()
            : await sucursalRepository.AddAsync(sucursal, ct);
    }
}
