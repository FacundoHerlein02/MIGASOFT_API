using BizCore.Results;
using BizDocumentos.Commands;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;

namespace BizDocumentos.UseCases;

/// <summary>
/// Servicio reutilizable, sin endpoint propio: emite un documento con numeración interna. Lo llaman los casos de uso
/// que generan documentos (ajustes, transferencias, ventas...) dentro de su propia transacción.
/// </summary>
public class EmisorDocumentos(IDocumentoRepository documentoRepository)
{
    /// <summary>
    /// Numera y graba el documento. Falla con <c>DOC_NUMERO_EN_USO</c> si el número tomado ya existe: el que emite
    /// tiene que deshacer su transacción, y así el contador vuelve a donde estaba.
    /// </summary>
    public async Task<Result<DocumentoEmitido>> EmitirAsync(EmisionDocumento emision, CancellationToken ct)
    {
        // El objeto y el prefijo son datos sembrados o validados antes: si faltan, es un error de configuración (500).
        var objeto = await documentoRepository.GetObjetoAsync(emision.ObjetoCodigo, ct)
            ?? throw new InvalidOperationException($"Falta el objeto de numeración '{emision.ObjetoCodigo}'.");

        if (objeto.RequierePuntoVenta)
            throw new InvalidOperationException(
                $"El objeto '{emision.ObjetoCodigo}' usa numeración fiscal (punto de venta): todavía no está soportada.");

        var prefijo = await documentoRepository.GetPrefijoSucursalAsync(emision.SucursalId, ct)
            ?? throw new InvalidOperationException($"No existe la sucursal {emision.SucursalId}.");

        var serie = new SerieInterna(objeto.Id, emision.TipoComprobanteId, emision.SucursalId,
            objeto.CortaPorAnio ? (short)emision.Fecha.Year : (short)0, prefijo);
        var numero = await documentoRepository.TomarNumeroAsync(emision.UserId, serie, ct);

        var id = await documentoRepository.InsertarAsync(emision.UserId, new Documento
        {
            TipoComprobanteId = emision.TipoComprobanteId,
            SecuenciaNumericaId = numero.SecuenciaNumericaId,
            SucursalId = emision.SucursalId,
            Prefijo = prefijo,
            Anio = serie.Anio,
            Numero = numero.Numero,
            Fecha = emision.Fecha,
            DocumentoOrigenId = emision.DocumentoOrigenId,
            Observaciones = emision.Observaciones
        }, ct);

        return id is { } documentoId
            ? Result<DocumentoEmitido>.Success(new DocumentoEmitido(documentoId, prefijo, numero.Numero))
            : Result<DocumentoEmitido>.Failure(Errors.Documentos.NumeroEnUso(prefijo, numero.Numero));
    }
}
