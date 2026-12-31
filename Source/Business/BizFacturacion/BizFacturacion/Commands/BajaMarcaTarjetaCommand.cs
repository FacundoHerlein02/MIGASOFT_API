namespace BizFacturacion.Commands;

/// <summary>Baja lógica de una marca de tarjeta sin planes vigentes.</summary>
public sealed record BajaMarcaTarjetaCommand(int UserId, int Id, byte[] RowVersion);
