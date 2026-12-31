using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Datos únicos y punto de venta de una sucursal, comunes al alta y a la modificación. Junta todos los errores en una respuesta.</summary>
public class ValidadorSucursal(ISucursalRepository sucursalRepository)
{
    private const string CampoPuntoVenta = "el punto de venta";

    /// <summary>actual es la sucursal como está guardada, o null en el alta.</summary>
    public async Task<Notificacion> ValidarAsync(Sucursal sucursal, Sucursal? actual, CancellationToken ct)
    {
        var enUso = await sucursalRepository.BuscarEnUsoAsync(sucursal.Codigo, sucursal.Descripcion, sucursal.Prefijo, actual?.Id, ct);

        var notificacion = new Notificacion();
        if (enUso.Codigo)
            notificacion.Agregar(Errors.Catalogos.SucursalCodigoEnUso);
        if (enUso.Descripcion)
            notificacion.Agregar(Errors.Catalogos.SucursalDescripcionEnUso);
        if (enUso.Prefijo)
            notificacion.Agregar(Errors.Catalogos.SucursalPrefijoEnUso);

        // Solo si cambia: con el que ya tenía inactivo, igual se tiene que poder corregir la descripción.
        if (sucursal.PuntoVentaId is { } puntoVentaId && puntoVentaId != actual?.PuntoVentaId
            && !await sucursalRepository.ExistePuntoVentaAsync(puntoVentaId, ct))
            notificacion.Agregar(Errors.Catalogos.ReferenciaInexistente(CampoPuntoVenta, puntoVentaId));
        return notificacion;
    }
}
