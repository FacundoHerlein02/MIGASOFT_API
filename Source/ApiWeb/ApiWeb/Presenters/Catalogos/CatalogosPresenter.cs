using ApiWeb.Contracts.Catalogos;
using BizCatalogos.Entities;

namespace ApiWeb.Presenters.Catalogos;

/// <summary>Traduce los catálogos transversales al contrato JSON. Funciones puras que usan los controllers.</summary>
public static class CatalogosPresenter
{
    public static IReadOnlyList<MonedaDTO> PresentMonedas(IReadOnlyList<Moneda> monedas) =>
        [.. monedas.Select(m => new MonedaDTO { Id = m.Id, Codigo = m.Codigo, Descripcion = m.Descripcion })];

    public static IReadOnlyList<ProvinciaDTO> PresentProvincias(IReadOnlyList<Provincia> provincias) =>
        [.. provincias.Select(p => new ProvinciaDTO { Id = p.Id, Nombre = p.Nombre })];

    public static LocalidadDTO PresentLocalidad(Localidad localidad) => new()
    {
        Id = localidad.Id,
        ProvinciaId = localidad.ProvinciaId,
        Nombre = localidad.Nombre,
        Activo = localidad.Activo,
        RowVersion = localidad.RowVersion
    };

    public static IReadOnlyList<LocalidadDTO> PresentLocalidades(IReadOnlyList<Localidad> localidades) =>
        [.. localidades.Select(PresentLocalidad)];

    public static SucursalDTO PresentSucursal(Sucursal sucursal) => new()
    {
        Id = sucursal.Id,
        Codigo = sucursal.Codigo,
        Descripcion = sucursal.Descripcion,
        Prefijo = sucursal.Prefijo,
        PuntoVentaId = sucursal.PuntoVentaId,
        ClienteConsumidorFinalId = sucursal.ClienteConsumidorFinalId,
        RowVersion = sucursal.RowVersion
    };

    public static IReadOnlyList<SucursalDTO> PresentSucursales(IReadOnlyList<Sucursal> sucursales) =>
        [.. sucursales.Select(PresentSucursal)];

    public static PuntoVentaDTO PresentPuntoVenta(PuntoVenta puntoVenta) => new()
    {
        Id = puntoVenta.Id,
        Numero = puntoVenta.Numero,
        Descripcion = puntoVenta.Descripcion,
        Activo = puntoVenta.Activo,
        RowVersion = puntoVenta.RowVersion
    };

    public static IReadOnlyList<PuntoVentaDTO> PresentPuntosVenta(IReadOnlyList<PuntoVenta> puntosVenta) =>
        [.. puntosVenta.Select(PresentPuntoVenta)];
}
