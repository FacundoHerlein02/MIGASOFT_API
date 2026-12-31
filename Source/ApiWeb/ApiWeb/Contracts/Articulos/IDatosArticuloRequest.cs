namespace ApiWeb.Contracts.Articulos;

/// <summary>Datos comunes del alta y la modificación de artículo, para validarlos con un único validador.</summary>
public interface IDatosArticuloRequest
{
    string Codigo { get; }
    string Descripcion { get; }
    string ArticuloTipoId { get; }
    int UnidadMedidaId { get; }
    bool ControlaStock { get; }
    int AlicuotaIVAId { get; }
    string? TratamientoIVA { get; }
    bool Activo { get; }
    IReadOnlyList<CodigoArticuloRequest> Codigos { get; }
}
