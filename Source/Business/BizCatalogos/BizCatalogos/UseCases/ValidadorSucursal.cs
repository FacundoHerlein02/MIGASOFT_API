using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Datos únicos de una sucursal, comunes al alta y a la modificación. Junta todos los repetidos en una respuesta.</summary>
public class ValidadorSucursal(ISucursalRepository sucursalRepository)
{
    public async Task<Notificacion> ValidarUnicosAsync(Sucursal sucursal, int? excluirId, CancellationToken ct)
    {
        var enUso = await sucursalRepository.BuscarEnUsoAsync(sucursal.Codigo, sucursal.Descripcion, sucursal.Prefijo, excluirId, ct);

        var notificacion = new Notificacion();
        if (enUso.Codigo)
            notificacion.Agregar(Errors.Catalogos.SucursalCodigoEnUso);
        if (enUso.Descripcion)
            notificacion.Agregar(Errors.Catalogos.SucursalDescripcionEnUso);
        if (enUso.Prefijo)
            notificacion.Agregar(Errors.Catalogos.SucursalPrefijoEnUso);
        return notificacion;
    }
}
