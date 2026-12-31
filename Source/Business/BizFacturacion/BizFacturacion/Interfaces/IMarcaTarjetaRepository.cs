using BizCore.Results;
using BizFacturacion.Entities;

namespace BizFacturacion.Interfaces;

/// <summary>Persistencia de las marcas de tarjeta. Una dada de baja no se lee ni se modifica.</summary>
public interface IMarcaTarjetaRepository
{
    /// <summary>Marcas sin baja, ordenadas por descripción. Las inactivas, solo si se piden.</summary>
    Task<IReadOnlyList<MarcaTarjeta>> GetAllAsync(bool incluirInactivas, CancellationToken ct);

    /// <summary>Una marca sin baja, activa o no. Si no existe → FAC_MARCA_TARJETA_NO_ENCONTRADA.</summary>
    Task<Result<MarcaTarjeta>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>Hay otra sin baja con esa descripción. excluirId deja afuera a la propia.</summary>
    Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId, CancellationToken ct);

    /// <summary>true si tiene algún plan sin baja, activo o no.</summary>
    Task<bool> TienePlanesAsync(int id, CancellationToken ct);

    /// <summary>Inserta y devuelve la marca con su Id. Descripción repetida → FAC_MARCA_TARJETA_EN_USO.</summary>
    Task<Result<MarcaTarjeta>> AddAsync(MarcaTarjeta marca, CancellationToken ct);

    /// <summary>Guarda descripción y estado. Descripción repetida → FAC_MARCA_TARJETA_EN_USO; otra versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result<MarcaTarjeta>> UpdateAsync(MarcaTarjeta marca, CancellationToken ct);

    /// <summary>Baja lógica. Si cambió la versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
