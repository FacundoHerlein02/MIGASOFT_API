namespace BizSeguridad.QueryResults;

/// <summary>
/// Lo que el login necesita de un usuario vigente. ClaveHash null = todavía no puede ingresar. SecurityStamp es el
/// leído junto con la clave: al guardar se compara, y si cambió (otra clave, reseteo, cierre de sesiones, desactivación)
/// el ingreso o el cambio de clave no se aplica.
/// </summary>
public sealed record DatosIngreso(int Id, string? ClaveHash, bool Activo, DateTime? BloqueadoHastaUtc, Guid SecurityStamp);
