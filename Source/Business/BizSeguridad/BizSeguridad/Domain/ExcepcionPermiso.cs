namespace BizSeguridad.Domain;

/// <summary>Excepción individual a los permisos de los grupos: Permitido = true lo da, false lo quita.</summary>
public sealed record ExcepcionPermiso(int PermisoId, bool Permitido);
