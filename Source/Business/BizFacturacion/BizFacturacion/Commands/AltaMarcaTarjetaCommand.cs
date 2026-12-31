namespace BizFacturacion.Commands;

/// <summary>Alta de una marca de tarjeta.</summary>
public sealed record AltaMarcaTarjetaCommand(int UserId, string Descripcion);
