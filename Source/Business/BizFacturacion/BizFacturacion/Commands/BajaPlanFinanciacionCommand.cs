namespace BizFacturacion.Commands;

/// <summary>Baja lógica de un plan. Los comprobantes que lo usaron lo conservan.</summary>
public sealed record BajaPlanFinanciacionCommand(int UserId, int Id, byte[] RowVersion);
