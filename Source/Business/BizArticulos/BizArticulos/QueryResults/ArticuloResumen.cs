namespace BizArticulos.QueryResults;

/// <summary>Fila de la búsqueda de artículos: lo justo para elegirlo en una grilla.</summary>
public sealed record ArticuloResumen(
    int Id, string Codigo, string Descripcion, string ArticuloTipoId, string UnidadMedidaSimbolo, bool ControlaStock, bool Activo);
