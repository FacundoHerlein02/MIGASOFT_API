namespace BizSeguridad.Commands;

/// <summary>Búsqueda por nombre de usuario, nombre o apellido. Trae activos e inactivos, nunca los dados de baja.</summary>
public sealed record BusquedaUsuariosCommand(string Texto, int Limite);
