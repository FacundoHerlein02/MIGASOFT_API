namespace BizFacturacion.Domain;

/// <summary>Códigos fijos de CondicionVenta (sembrados en DataBase/Tablas/CondicionVenta.sql).</summary>
public static class CodigosCondicionVenta
{
    /// <summary>Todo en un pago y sin interés.</summary>
    public const string Contado = "CONTADO";

    /// <summary>Cuotas con tarjeta, solas o combinadas con otros pagos.</summary>
    public const string Tarjeta = "TARJETA";
}
