namespace BizDocumentos.Domain;

/// <summary>
/// Códigos fijos de TipoComprobante que el código emite solo, sin que el usuario elija el tipo
/// (sembrados en DataBase/Tablas/TipoComprobante.sql).
/// </summary>
public static class CodigosTipoComprobante
{
    public const string FacturaA = "FACTA";

    public const string FacturaB = "FACTB";

    public const string TransferenciaSalida = "TRS";

    public const string TransferenciaEntrada = "TRE";
}
