using BizArticulos.Commands;
using BizArticulos.Entities;
using BizArticulos.QueryResults;

namespace TestsUnidad.Articulos;

/// <summary>Datos de artículo para los tests de reglas y casos de uso.</summary>
internal static class DatosArticuloPrueba
{
    public const int UnidadKg = 2;
    public const int AlicuotaGeneral = 5;

    public static DatosArticulo Datos(
        string codigo = "PAN01",
        string tipo = "P",
        int unidad = UnidadKg,
        bool controlaStock = true,
        int alicuota = AlicuotaGeneral,
        params DatosCodigoArticulo[] codigos) =>
        new(codigo, "Pan francés", tipo, unidad, controlaStock, alicuota, Activo: true, codigos);

    public static DatosCodigoArticulo Codigo(string codigo, int id = 0) => new(id, codigo, EsInterno: false, Activo: true);

    public static ArticuloDetalle Detalle(int id, int unidad = UnidadKg, bool controlaStock = true, params int[] codigoIds) => new(
        new Articulo
        {
            Id = id,
            Codigo = "PAN01",
            Descripcion = "Pan francés",
            ArticuloTipoId = "P",
            UnidadMedidaId = unidad,
            ControlaStock = controlaStock,
            AlicuotaIVAId = AlicuotaGeneral,
            TratamientoIVA = "G",
            Activo = true
        },
        [.. codigoIds.Select(c => new ArticuloCodigo { Id = c, ArticuloId = id, Codigo = $"779{c}", Activo = true })]);
}
