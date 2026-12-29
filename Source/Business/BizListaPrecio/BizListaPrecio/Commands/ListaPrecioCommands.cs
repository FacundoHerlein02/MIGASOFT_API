namespace BizListaPrecio.Commands;

/// <summary>Alta de una lista. Nace activa y sin precios. UserId es quien la crea: queda en la auditoría.</summary>
public sealed record AltaListaPrecioCommand(int UserId, string Codigo, string Descripcion, int MonedaId, bool EsPredeterminada);

/// <summary>Estado final de la lista. La moneda no cambia. RowVersion es la versión que se leyó en el GET.</summary>
public sealed record ModificacionListaPrecioCommand(
    int UserId, int Id, byte[] RowVersion, string Codigo, string Descripcion, bool Activo, bool EsPredeterminada);

/// <summary>Baja lógica de una lista. RowVersion es la versión que se leyó en el GET.</summary>
public sealed record BajaListaPrecioCommand(int UserId, int Id, byte[] RowVersion);

/// <summary>Asigna una lista a un cliente, o se la quita.</summary>
public sealed record ListaClienteCommand(int UserId, int ClienteId, int ListaPrecioId);
