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
/// Ajuste manual de stock: emite el documento (numerado solo) y registra sus líneas en el kardex y el stock, todo en
/// una transacción. Devuelve el movimiento emitido.
/// </summary>
public class AddAjusteStockUseCase(
    IUnitOfWork unitOfWork,
    IReferenciasMovimientoStock referencias,
    IMovimientoStockRepository movimientoRepository,
    EmisorDocumentos emisor,
    RegistradorStock registrador,
    TimeProvider timeProvider)
{
    public async Task<Result<MovimientoStockDetalle>> ExecuteAsync(AjusteStockCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<MovimientoStockDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasMovimientoStock.ValidarLineas(comando.Lineas));

        var tipo = await referencias.GetTipoAsync(comando.TipoComprobanteId, ct);
        if (tipo is not { GrupoCodigo: GruposTipoComprobante.AjustesStock, ImpactoStock: not null })
            notificacion.Agregar(Errors.Articulos.TipoAjusteInvalido(comando.TipoComprobanteId));

        if (!await referencias.ExisteSucursalAsync(comando.SucursalId, ct))
            notificacion.Agregar(Errors.Articulos.ReferenciaInexistente("la sucursal", comando.SucursalId.ToString()));

        var ids = comando.Lineas.Select(l => l.ArticuloId).Distinct().ToList();
        notificacion.Agregar(ReglasMovimientoStock.ValidarArticulos(ids, await referencias.GetArticulosAsync(ids, ct)));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<MovimientoStockDetalle>();

        var ahora = timeProvider.GetLocalNow().DateTime;

        // Número, documento, kardex y stock juntos: si algo falla, se deshace todo y el número no se consume.
        var emision = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var documento = await emisor.EmitirAsync(new EmisionDocumento(
                comando.UserId, ObjetosSecuencia.MovimientoStock, tipo!.Id, comando.SucursalId,
                DateOnly.FromDateTime(ahora), comando.Observaciones), token);
            if (!documento.IsSuccess)
                return documento.ToFailure<int>();
            var documentoId = documento.Value!.Id;

            var registro = await registrador.RegistrarAsync(comando.UserId,
                new MovimientoStock(documentoId, comando.SucursalId, tipo.ImpactoStock!, ahora, comando.Lineas), token);

            return registro.IsSuccess ? Result<int>.Success(documentoId) : registro.ToFailure<int>();
        }, ct);

        if (!emision.IsSuccess)
            return emision.ToFailure<MovimientoStockDetalle>();

        return await movimientoRepository.GetDetalleAsync(emision.Value, ct) is { } detalle
            ? Result<MovimientoStockDetalle>.Success(detalle)
            : throw new InvalidOperationException($"No se encontró el movimiento {emision.Value} recién emitido.");
    }
}
