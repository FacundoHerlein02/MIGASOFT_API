namespace BizFacturacion.Commands;

/// <summary>Estado final de una marca de tarjeta.</summary>
public sealed record ModificacionMarcaTarjetaCommand(int UserId, int Id, string Descripcion, bool Activo, byte[] RowVersion);
