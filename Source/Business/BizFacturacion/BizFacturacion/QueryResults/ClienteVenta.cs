namespace BizFacturacion.QueryResults;

/// <summary>Lo que la factura necesita del cliente. CategoriaIVA es el código (CodigosCategoriaIVA).</summary>
public sealed record ClienteVenta(int Id, string RazonSocial, string CUIT, string CategoriaIVA, bool EsConsumidorFinal, bool Activo);
