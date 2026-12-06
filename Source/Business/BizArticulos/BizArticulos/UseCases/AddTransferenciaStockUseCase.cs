using BizArticulos.Commands;
using BizArticulos.Domain;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Interfaces;
using BizCore.Results;
using BizDocumentos.Commands;
using BizDocumentos.Domain;
using BizDocumentos.UseCases;

namespace BizArticulos.UseCases;

/// <summary>
/// Transferencia entre sucursales: emite la salida (TRS) en el origen y la entrada (TRE) en el destino, enlazada a la
/// salida, y mueve el stock de las dos, todo en una transacción. Devuelve los dos documentos.
/// </summary>
public class AddTransferenciaStockUseCase(
    IUnitOfWork unitOfWork,
    IReferenciasMovimientoStock referencias,
    IMovimientoStockRepository movimientoRepository,
    EmisorDocumentos emisor,
    RegistradorStock registrador,
    TimeProvider timeProvider)
{
    public async Task<Result<TransferenciaStockDetalle>> ExecuteAsync(TransferenciaStockCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<TransferenciaStockDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasMovimientoStock.ValidarLineas(comando.Lineas));

        if (comando.SucursalOrigenId == comando.SucursalDestinoId)
            notificacion.Agregar(Errors.Articulos.TransferenciaMismaSucursal);

        if (!await referencias.ExisteSucursalAsync(comando.SucursalOrigenId, ct))
            notificacion.Agregar(Errors.Articulos.ReferenciaInexistente("la sucursal de origen", comando.SucursalOrigenId.ToString()));

        if (comando.SucursalDestinoId != comando.SucursalOrigenId && !await referencias.ExisteSucursalAsync(comando.SucursalDestinoId, ct))
            notificacion.Agregar(Errors.Articulos.ReferenciaInexistente("la sucursal de destino", comando.SucursalDestinoId.ToString()));

        var ids = comando.Lineas.Select(l => l.ArticuloId).Distinct().ToList();
        notificacion.Agregar(ReglasMovimientoStock.ValidarArticulos(ids, await referencias.GetArticulosAsync(ids, ct)));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<TransferenciaStockDetalle>();

        var salida = await TipoSembradoAsync(CodigosTipoComprobante.TransferenciaSalida, ImpactosStock.Resta, ct);
        var entrada = await TipoSembradoAsync(CodigosTipoComprobante.TransferenciaEntrada, ImpactosStock.Suma, ct);
        var ahora = timeProvider.GetLocalNow().DateTime;
        var fecha = DateOnly.FromDateTime(ahora);

        // Los dos documentos, el kardex y el stock juntos: si algo falla, se deshace todo y no se consume ningún número.
        var emision = await unitOfWork.ExecuteInTransactionAsync<Result<(int, int)>>(async token =>
        {
            var trs = await emisor.EmitirAsync(new EmisionDocumento(
                comando.UserId, ObjetosSecuencia.MovimientoStock, salida.Id, comando.SucursalOrigenId, fecha, comando.Observaciones), token);
            if (!trs.IsSuccess)
                return trs.ToFailure<(int, int)>();
            var salidaId = trs.Value!.Id;

            var tre = await emisor.EmitirAsync(new EmisionDocumento(
                comando.UserId, ObjetosSecuencia.MovimientoStock, entrada.Id, comando.SucursalDestinoId, fecha, comando.Observaciones,
                DocumentoOrigenId: salidaId), token);
            if (!tre.IsSuccess)
                return tre.ToFailure<(int, int)>();
            var entradaId = tre.Value!.Id;

            // Las patas van en orden de sucursal, no de origen a destino: así una transferencia 1→2 y una 2→1 bloquean
            // las filas de stock en la misma secuencia y no se esperan una a la otra (deadlock).
            MovimientoStock[] patas =
            [
                new(salidaId, comando.SucursalOrigenId, ImpactosStock.Resta, ahora, comando.Lineas),
                new(entradaId, comando.SucursalDestinoId, ImpactosStock.Suma, ahora, comando.Lineas)
            ];
            foreach (var pata in patas.OrderBy(p => p.SucursalId))
            {
                var registro = await registrador.RegistrarAsync(comando.UserId, pata, token);
                if (!registro.IsSuccess)
                    return registro.ToFailure<(int, int)>();
            }

            return Result<(int, int)>.Success((salidaId, entradaId));
        }, ct);

        if (!emision.IsSuccess)
            return emision.ToFailure<TransferenciaStockDetalle>();

        var (salidaEmitida, entradaEmitida) = emision.Value;
        return Result<TransferenciaStockDetalle>.Success(new TransferenciaStockDetalle(
            await DetalleAsync(salidaEmitida, ct), await DetalleAsync(entradaEmitida, ct)));
    }

    // Los tipos de transferencia son semillas de los scripts: si faltan o no tienen el impacto esperado, es configuración rota.
    private async Task<TipoMovimientoStock> TipoSembradoAsync(string codigo, string impacto, CancellationToken ct) =>
        await referencias.GetTipoPorCodigoAsync(codigo, ct) is { GrupoCodigo: GruposTipoComprobante.TransferenciasStock } tipo
        && tipo.ImpactoStock == impacto
            ? tipo
            : throw new InvalidOperationException(
                $"Falta el tipo de comprobante '{codigo}' vigente del grupo {GruposTipoComprobante.TransferenciasStock} con impacto '{impacto}'.");

    private async Task<MovimientoStockDetalle> DetalleAsync(int documentoId, CancellationToken ct) =>
        await movimientoRepository.GetDetalleAsync(documentoId, ct)
        ?? throw new InvalidOperationException($"No se encontró el movimiento {documentoId} recién emitido.");
}
