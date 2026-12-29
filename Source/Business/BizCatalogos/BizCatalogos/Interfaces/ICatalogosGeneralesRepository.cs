using BizCatalogos.Entities;

namespace BizCatalogos.Interfaces;

/// <summary>Catálogos transversales de solo lectura. Traen lo activo y sin baja.</summary>
public interface ICatalogosGeneralesRepository
{
    /// <summary>Monedas ordenadas por código.</summary>
    Task<IReadOnlyList<Moneda>> GetMonedasAsync(CancellationToken ct);

    /// <summary>Provincias ordenadas por nombre.</summary>
    Task<IReadOnlyList<Provincia>> GetProvinciasAsync(CancellationToken ct);
}
