namespace BizArticulos.Domain;

/// <summary>Ids fijos de ArticuloTipo (sembrados en DataBase/Tablas/ArticuloTipo.sql). El dominio decide reglas según el tipo.</summary>
public static class TiposArticulo
{
    public const string Producto = "P";

    public const string MateriaPrima = "M";

    public const string Insumo = "I";

    /// <summary>Un servicio no es mercadería: nunca controla stock.</summary>
    public const string Servicio = "S";
}
