namespace BizFacturacion.Commands;

/// <summary>Lo único que cambia de un plan después del alta: su descripción y si está activo.</summary>
public sealed record ModificacionPlanFinanciacionCommand(int UserId, int Id, string Descripcion, bool Activo, byte[] RowVersion);
