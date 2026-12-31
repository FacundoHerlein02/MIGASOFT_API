namespace BizDocumentos.Domain;

/// <summary>Códigos fijos de SecuenciaObjeto (sembrados en DataBase/Tablas/SecuenciaObjeto.sql): qué se numera.</summary>
public static class ObjetosSecuencia
{
    public const string MovimientoStock = "MOVIMIENTO_STOCK";

    /// <summary>Facturas y notas de clientes: numeración fiscal, por punto de venta y tipo.</summary>
    public const string Comprobante = "COMPROBANTE";
}
