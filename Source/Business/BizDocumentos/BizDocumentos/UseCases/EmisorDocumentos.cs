using BizCore.Results;
using BizDocumentos.Commands;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;

namespace BizDocumentos.UseCases;

/// <summary>
/// Servicio reutilizable, sin endpoint propio: numera y graba un documento. Lo llaman los casos de uso que generan
/// documentos (ajustes, transferencias, ventas...) dentro de su propia transacción. La numeración es fiscal (punto de
/// venta) o interna (prefijo de la sucursal) según lo que pida el objeto.
/// </summary>
public class EmisorDocumentos(IDocumentoRepository documentoRepository, TimeProvider timeProvider)
{
    /// <summary>
    /// Si falla, el que emite tiene que deshacer su transacción: así el contador vuelve a donde estaba. Un número que no
    /// cierra con lo ya emitido nunca se corrige ni se saltea solo: lo revisa una persona.
    /// </summary>
    public async Task<Result<DocumentoEmitido>> EmitirAsync(EmisionDocumento emision, CancellationToken ct)
    {
        // El objeto es un dato sembrado: si falta, es un error de configuración (500).
        var objeto = await documentoRepository.GetObjetoAsync(emision.ObjetoCodigo, ct)
            ?? throw new InvalidOperationException($"Falta el objeto de numeración '{emision.ObjetoCodigo}'.");

        var serie = objeto.RequierePuntoVenta
            ? await SerieFiscalAsync(objeto, emision, ct)
            : Result<SerieNumeracion>.Success(await SerieInternaAsync(objeto, emision, ct));

        return serie.IsSuccess
            ? await NumerarYGrabarAsync(serie.Value!, emision, ct)
            : serie.ToFailure<DocumentoEmitido>();
    }

    private async Task<SerieNumeracion> SerieInternaAsync(SecuenciaObjeto objeto, EmisionDocumento emision, CancellationToken ct)
    {
        // La sucursal ya la validó el que emite: si falta, es un error de programación (500).
        var prefijo = await documentoRepository.GetPrefijoSucursalAsync(emision.SucursalId, ct)
            ?? throw new InvalidOperationException($"No existe la sucursal {emision.SucursalId}.");

        return SerieNumeracion.Interna(objeto.Id, emision.TipoComprobanteId, emision.SucursalId,
            objeto.CortaPorAnio ? (short)emision.Fecha.Year : (short)0, prefijo);
    }

    private async Task<Result<SerieNumeracion>> SerieFiscalAsync(SecuenciaObjeto objeto, EmisionDocumento emision, CancellationToken ct)
    {
        var puntoVenta = await documentoRepository.GetPuntoVentaCompartidoAsync(emision.SucursalId, ct);
        if (puntoVenta is null)
            return Result<SerieNumeracion>.Failure(Errors.Documentos.SucursalSinPuntoVenta);

        if (!puntoVenta.Habilitado)
            return Result<SerieNumeracion>.Failure(Errors.Documentos.PuntoVentaInactivo(puntoVenta.Numero));

        // Una fecha futura cargada por error trabaría la serie hasta ese día: los siguientes no pueden ser anteriores.
        return emision.Fecha > DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)
            ? Result<SerieNumeracion>.Failure(Errors.Documentos.FechaFutura)
            : Result<SerieNumeracion>.Success(SerieNumeracion.Fiscal(objeto.Id, emision.TipoComprobanteId, puntoVenta.Numero));
    }

    private async Task<Result<DocumentoEmitido>> NumerarYGrabarAsync(SerieNumeracion serie, EmisionDocumento emision, CancellationToken ct)
    {
        var numero = await documentoRepository.TomarNumeroAsync(emision.UserId, serie, ct);

        // Va después de tomar el número: con el contador bloqueado, nadie más agrega documentos a la serie.
        if (await ValidarCorrelatividadAsync(serie, numero.Numero, emision.Fecha, ct) is { } error)
            return Result<DocumentoEmitido>.Failure(error);

        var id = await documentoRepository.InsertarAsync(emision.UserId, new Documento
        {
            TipoComprobanteId = emision.TipoComprobanteId,
            SecuenciaNumericaId = numero.SecuenciaNumericaId,
            SucursalId = emision.SucursalId,
            PuntoVenta = serie.PuntoVenta,
            Prefijo = serie.Prefijo,
            Anio = serie.Anio,
            Numero = numero.Numero,
            Fecha = emision.Fecha,
            DocumentoOrigenId = emision.DocumentoOrigenId,
            Observaciones = emision.Observaciones
        }, ct);

        return id is { } documentoId
            ? Result<DocumentoEmitido>.Success(new DocumentoEmitido(documentoId, serie.Encabezado, numero.Numero))
            : Result<DocumentoEmitido>.Failure(Errors.Documentos.NumeroEnUso(serie.Encabezado, numero.Numero));
    }

    /// <summary>
    /// ARCA autoriza solo el número siguiente al último, con fecha igual o posterior: un hueco o una fecha atrasada
    /// trabaría a todos los que vienen después. Sin documentos previos vale el número del contador, que puede haberse
    /// cargado a mano para seguir desde otro sistema.
    /// </summary>
    private async Task<AppError?> ValidarCorrelatividadAsync(SerieNumeracion serie, long numero, DateOnly fecha, CancellationToken ct)
    {
        if (serie.PuntoVenta is not { } puntoVenta
            || await documentoRepository.GetUltimoFiscalAsync(serie.TipoComprobanteId, puntoVenta, ct) is not { } ultimo)
            return null;

        if (numero != ultimo.Numero + 1)
            return Errors.Documentos.NumeracionDesincronizada(serie.Encabezado, numero, ultimo.Numero);

        return fecha < ultimo.Fecha ? Errors.Documentos.FechaAnterior(serie.Encabezado, ultimo.Numero, ultimo.Fecha) : null;
    }
}
