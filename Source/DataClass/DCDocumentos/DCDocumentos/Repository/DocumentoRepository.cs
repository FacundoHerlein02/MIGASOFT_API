using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCDocumentos.Repository;

public class DocumentoRepository(AppDbContext dbContext, TimeProvider timeProvider) : IDocumentoRepository
{
    private const string IndiceUnicoSerie = "UX_SecuenciaNumerica_Serie";
    // Los dos índices que impiden repetir un número: dentro de la serie y en la identidad del documento.
    private static readonly string[] IndicesUnicosNumero = ["UX_Documento_Secuencia_Numero", "UX_Documento_Tipo_Serie_Numero"];
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    public Task<SecuenciaObjeto?> GetObjetoAsync(string codigo, CancellationToken ct) =>
        dbContext.SecuenciaObjeto
            .Where(o => o.Codigo == codigo && !o.IsDeleted)
            .Select(o => new SecuenciaObjeto
            {
                Id = o.Id,
                Codigo = o.Codigo,
                Descripcion = o.Descripcion,
                CortaPorAnio = o.CortaPorAnio,
                RequierePuntoVenta = o.RequierePuntoVenta,
                Activo = o.Activo
            })
            .FirstOrDefaultAsync(ct);

    public Task<string?> GetPrefijoSucursalAsync(int sucursalId, CancellationToken ct) =>
        dbContext.Sucursal.Where(s => s.Id == sucursalId).Select(s => s.Prefijo).FirstOrDefaultAsync(ct);

    public async Task<NumeroTomado> TomarNumeroAsync(int userId, SerieInterna serie, CancellationToken ct)
    {
        var serieId = await BuscarSerieAsync(serie, ct) ?? await CrearSerieAsync(userId, serie, ct);
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        // El UPDATE bloquea la fila hasta el commit: la emisión que viene atrás espera y toma el número siguiente.
        await dbContext.SecuenciaNumerica
            .Where(s => s.Id == serieId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.UltimoNumero, x => x.UltimoNumero + 1)
                .SetProperty(x => x.UpdatedUserId, userId)
                .SetProperty(x => x.UpdatedDateUtc, ahoraUtc), ct);

        // Con la fila bloqueada por esta transacción, nadie más la cambia entre el UPDATE y esta lectura.
        var numero = await dbContext.SecuenciaNumerica
            .Where(s => s.Id == serieId)
            .Select(s => s.UltimoNumero)
            .SingleAsync(ct);

        return new NumeroTomado(serieId, numero);
    }

    public async Task<int?> InsertarAsync(int userId, Documento documento, CancellationToken ct)
    {
        var model = new Models.Documento
        {
            TipoComprobanteId = documento.TipoComprobanteId,
            SecuenciaNumericaId = documento.SecuenciaNumericaId,
            SucursalId = documento.SucursalId,
            PuntoVenta = documento.PuntoVenta,
            Prefijo = documento.Prefijo,
            Anio = documento.Anio,
            Numero = documento.Numero,
            Fecha = documento.Fecha,
            DocumentoOrigenId = documento.DocumentoOrigenId,
            Observaciones = documento.Observaciones,
            CreateUserId = userId,
            CreatedDateUtc = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Documento.Add(model);
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return model.Id;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
                                           && IndicesUnicosNumero.Any(sql.Message.Contains))
        {
            // Con el número tomado bajo bloqueo, esto solo pasa si el contador quedó por detrás de lo grabado.
            dbContext.Entry(model).State = EntityState.Detached;
            return null;
        }
    }

    private Task<int?> BuscarSerieAsync(SerieInterna serie, CancellationToken ct) =>
        dbContext.SecuenciaNumerica
            .Where(s => s.ObjetoId == serie.ObjetoId && s.TipoComprobanteId == serie.TipoComprobanteId
                && s.SucursalId == serie.SucursalId && s.Anio == serie.Anio && s.PuntoVenta == null
                && s.Prefijo == serie.Prefijo && !s.IsDeleted)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Crea la serie la primera vez que se usa. Si otra emisión la creó al mismo tiempo, el índice único frena esta
    /// (después de esperar a que la otra confirme) y se usa la que quedó.
    /// </summary>
    private async Task<int> CrearSerieAsync(int userId, SerieInterna serie, CancellationToken ct)
    {
        var model = new Models.SecuenciaNumerica
        {
            ObjetoId = serie.ObjetoId,
            TipoComprobanteId = serie.TipoComprobanteId,
            SucursalId = serie.SucursalId,
            Anio = serie.Anio,
            Prefijo = serie.Prefijo,
            CreateUserId = userId,
            CreatedDateUtc = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.SecuenciaNumerica.Add(model);
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return model.Id;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
                                           && sql.Message.Contains(IndiceUnicoSerie))
        {
            // El INSERT falló solo: la transacción sigue viva. Se suelta la fila que no entró y se lee la ganadora.
            dbContext.Entry(model).State = EntityState.Detached;
            return await BuscarSerieAsync(serie, ct)
                ?? throw new InvalidOperationException("La serie chocó con otra que después no se encontró.", ex);
        }
    }
}
