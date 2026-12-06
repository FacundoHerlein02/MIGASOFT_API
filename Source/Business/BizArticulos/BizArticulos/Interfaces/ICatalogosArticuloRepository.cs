using BizArticulos.Entities;

namespace BizArticulos.Interfaces;

/// <summary>Catálogos del alta de artículos. Solo devuelven lo vigente: activo y sin baja.</summary>
public interface ICatalogosArticuloRepository
{
    /// <summary>Tipos de artículo vigentes, ordenados por descripción.</summary>
    Task<IReadOnlyList<ArticuloTipo>> GetTiposAsync(CancellationToken ct);

    /// <summary>Unidades de medida vigentes, ordenadas por descripción.</summary>
    Task<IReadOnlyList<UnidadMedida>> GetUnidadesMedidaAsync(CancellationToken ct);
}
