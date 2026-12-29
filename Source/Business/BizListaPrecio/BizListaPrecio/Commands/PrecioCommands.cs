namespace BizListaPrecio.Commands;

/// <summary>Precio sin IVA de un artículo, por unidad base.</summary>
public sealed record PrecioNuevo(int ArticuloId, decimal Precio);

/// <summary>Precio nuevo de una fila ya cargada. RowVersion es la versión que se leyó en el GET.</summary>
public sealed record PrecioModificado(int DetalleId, decimal Precio, byte[] RowVersion);

/// <summary>Carga de precios de artículos que todavía no están en la lista. Todo o nada.</summary>
public sealed record AltaPreciosCommand(int UserId, int ListaPrecioId, IReadOnlyList<PrecioNuevo> Precios);

/// <summary>Cambio de precios ya cargados. Solo lleva las filas que cambiaron. Todo o nada.</summary>
public sealed record ModificacionPreciosCommand(int UserId, int ListaPrecioId, IReadOnlyList<PrecioModificado> Precios);

/// <summary>Quita un precio de la lista.</summary>
public sealed record BajaPrecioCommand(int UserId, int ListaPrecioId, int DetalleId, byte[] RowVersion);

/// <summary>Página de precios de una lista. Texto busca en el código y la descripción del artículo; vacío trae todos.</summary>
public sealed record FiltroPrecios(int ListaPrecioId, string Texto, int NumeroPagina, int TamanioPagina);

/// <summary>Qué precio paga un cliente. ListaPrecioId solo hace falta si tiene varias listas en esa moneda.</summary>
public sealed record ConsultaPreciosCliente(int ClienteId, int MonedaId, int? ListaPrecioId, IReadOnlyList<int> ArticuloIds);
