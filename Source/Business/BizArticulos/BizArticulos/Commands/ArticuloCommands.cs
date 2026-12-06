namespace BizArticulos.Commands;

/// <summary>Alta de un artículo con sus códigos. UserId es quien lo crea: queda en la auditoría.</summary>
public sealed record AltaArticuloCommand(int UserId, DatosArticulo Datos);

/// <summary>
/// Estado final del artículo y sus códigos. RowVersion es la versión que la UI leyó en el GET.
/// Códigos con Id = modificar, sin Id = nuevo, el que no viene = se da de baja.
/// </summary>
public sealed record ModificacionArticuloCommand(int UserId, int ArticuloId, byte[] RowVersion, DatosArticulo Datos);

/// <summary>Baja lógica de un artículo. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaArticuloCommand(int UserId, int ArticuloId, byte[] RowVersion);

/// <summary>Búsqueda de artículos por código, descripción o código de barras exacto.</summary>
public sealed record BusquedaArticulosCommand(string Texto, int Limite);
