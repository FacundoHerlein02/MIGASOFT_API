namespace BizDocumentos.Domain;

/// <summary>Códigos fijos de TipoComprobanteGrupo: el origen de un documento (sembrados en DataBase/Tablas/TipoComprobanteGrupo.sql).</summary>
public static class GruposTipoComprobante
{
    /// <summary>Ajustes manuales de stock: ingreso, egreso y merma. Los únicos que se cargan a mano.</summary>
    public const string AjustesStock = "AJUSTES_STOCK";

    public const string TransferenciasStock = "TRANSFERENCIAS_STOCK";
}
