using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Datos únicos, punto de venta y consumidor final de una sucursal, comunes al alta y a la modificación. Junta todos los errores en una respuesta.</summary>
public class ValidadorSucursal(ISucursalRepository sucursalRepository)
{
    private const string CampoPuntoVenta = "el punto de venta";
    private const string CampoConsumidorFinal = "el cliente consumidor final";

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

        if (sucursal.ClienteConsumidorFinalId is { } clienteId && clienteId != actual?.ClienteConsumidorFinalId
            && !await sucursalRepository.ExisteConsumidorFinalAsync(clienteId, ct))
            notificacion.Agregar(Errors.Catalogos.ReferenciaInexistente(CampoConsumidorFinal, clienteId));

        return notificacion;
    }
}
