namespace BizSeguridad.Commands;

/// <summary>
/// Alta del primer administrador desde la consola (comando crear-admin). <paramref name="Origen"/> es el detalle de la
/// bitácora: quién lo corrió y en qué máquina (<c>OrigenConsola</c>).
/// </summary>
public sealed record AltaAdministradorInicialCommand(string NombreUsuario, string Nombre, string Apellido, string Origen);
