namespace BizFacturacion.QueryResults;

/// <summary>Lo que la factura necesita del cliente. LetraFactura es la de su categoría de IVA.</summary>
public sealed record ClienteVenta(
    int Id, string RazonSocial, string CUIT, int CategoriaIVAId, string LetraFactura, bool EsConsumidorFinal, bool Activo);
