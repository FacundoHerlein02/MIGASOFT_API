using BizDocumentos.Entities;
using BizDocumentos.QueryResults;

namespace BizDocumentos.Interfaces;

/// <summary>Numeración y alta de documentos. Todo corre dentro de la transacción del que emite.</summary>
public interface IDocumentoRepository
{
    /// <summary>El objeto de numeración por su código, o null si no existe.</summary>
    Task<SecuenciaObjeto?> GetObjetoAsync(string codigo, CancellationToken ct);

    /// <summary>Prefijo de la sucursal. Se lee aunque esté dada de baja: el prefijo es de ella para siempre.</summary>
    Task<string?> GetPrefijoSucursalAsync(int sucursalId, CancellationToken ct);

    /// <summary>
    /// Busca la serie (o la crea con UltimoNumero 0) y le suma 1 con un UPDATE atómico. La fila queda bloqueada hasta
    /// el fin de la transacción: dos emisiones a la vez nunca toman el mismo número, y si la transacción se deshace
    /// el número vuelve a estar libre.
    /// </summary>
    Task<NumeroTomado> TomarNumeroAsync(int userId, SerieInterna serie, CancellationToken ct);

    /// <summary>
    /// Inserta la cabecera del documento y devuelve su Id, o null si su número ya está usado (la serie está
    /// desincronizada). En ese caso no inserta nada y la transacción sigue viva para que el que emite la deshaga.
    /// </summary>
    Task<int?> InsertarAsync(int userId, Documento documento, CancellationToken ct);
}
