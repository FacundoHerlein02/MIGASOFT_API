namespace BizDocumentos.QueryResults;

/// <summary>Identidad de una serie interna: un contador por objeto, tipo, sucursal y año (0 si no corta por año).</summary>
public sealed record SerieInterna(short ObjetoId, int TipoComprobanteId, int SucursalId, short Anio, string Prefijo);

/// <summary>El número que se tomó de una serie, y la serie de la que salió.</summary>
public sealed record NumeroTomado(int SecuenciaNumericaId, long Numero);

/// <summary>El documento recién emitido: su Id y su identidad visible (prefijo-número).</summary>
public sealed record DocumentoEmitido(int Id, string Prefijo, long Numero);
