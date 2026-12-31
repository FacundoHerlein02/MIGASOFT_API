namespace BizCatalogos.Commands;

/// <summary>Estado final de una localidad. Inactiva deja de ofrecerse, pero quien ya la usa la conserva.</summary>
public sealed record ModificacionLocalidadCommand(int UserId, int Id, string Nombre, bool Activo, byte[] RowVersion);
