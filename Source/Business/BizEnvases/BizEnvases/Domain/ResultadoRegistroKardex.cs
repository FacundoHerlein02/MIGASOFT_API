namespace BizEnvases.Domain;

/// <summary>
/// Qué pasó al persistir un lote de kardex. El repositorio informa el resultado;
/// el caso de uso decide a qué error de negocio corresponde.
/// </summary>
public enum ResultadoRegistroKardex
{
    /// <summary>El lote se guardó completo.</summary>
    Registrado,

    /// <summary>La fila de stock existe, pero tiene menos unidades de las que el lote resta.</summary>
    StockNegativo,

    /// <summary>El lote resta stock de un envase/sucursal que no tiene fila de stock.</summary>
    StockInsuficiente,

    /// <summary>La fila de saldo del cliente existe, pero el lote le dejaría envases a favor.</summary>
    SaldoClienteAFavor,

    /// <summary>El lote baja la deuda de un cliente que no adeuda ese envase.</summary>
    ClienteNoAdeuda
}
