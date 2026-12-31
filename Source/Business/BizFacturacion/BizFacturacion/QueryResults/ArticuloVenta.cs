namespace BizFacturacion.QueryResults;

/// <summary>Lo que la factura congela de un artículo. AlicuotaIVA es el porcentaje.</summary>
public sealed record ArticuloVenta(
    int Id, string Codigo, string Descripcion, string UnidadSimbolo, bool ControlaStock, bool Activo,
    string TratamientoIVA, int AlicuotaIVAId, decimal AlicuotaIVA);
