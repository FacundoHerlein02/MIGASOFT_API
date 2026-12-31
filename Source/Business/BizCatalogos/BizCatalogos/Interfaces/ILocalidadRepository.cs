using BizCatalogos.Entities;
using BizCore.Results;

namespace BizCatalogos.Interfaces;

/// <summary>Persistencia de las localidades. Una localidad dada de baja no se lee ni se modifica.</summary>
public interface ILocalidadRepository
{
    /// <summary>Localidades sin baja de una provincia, ordenadas por nombre. Las inactivas, solo si se piden.</summary>
    Task<IReadOnlyList<Localidad>> GetByProvinciaAsync(int provinciaId, bool incluirInactivas, CancellationToken ct);

    /// <summary>Una localidad sin baja, activa o no. Si no existe → CAT_LOCALIDAD_NO_ENCONTRADA.</summary>
    Task<Result<Localidad>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>true si la provincia existe y no está dada de baja.</summary>
    Task<bool> ExisteProvinciaAsync(int provinciaId, CancellationToken ct);

    /// <summary>Hay otra con ese nombre en la provincia, sin distinguir tildes ni mayúsculas. excluirId deja afuera a la propia.</summary>
    Task<bool> ExisteNombreAsync(int provinciaId, string nombre, int? excluirId, CancellationToken ct);

    /// <summary>true si la usa una dirección vigente de un cliente vigente.</summary>
    Task<bool> LaUsanClientesAsync(int id, CancellationToken ct);

    /// <summary>Inserta y devuelve la localidad con su Id. Nombre repetido en la provincia → CAT_LOCALIDAD_DUPLICADA.</summary>
    Task<Result<Localidad>> AddAsync(Localidad localidad, CancellationToken ct);

    /// <summary>Guarda nombre y estado; la provincia no cambia. Nombre repetido → CAT_LOCALIDAD_DUPLICADA; otra versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result<Localidad>> UpdateAsync(Localidad localidad, CancellationToken ct);

    /// <summary>Baja lógica. Si cambió la versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
