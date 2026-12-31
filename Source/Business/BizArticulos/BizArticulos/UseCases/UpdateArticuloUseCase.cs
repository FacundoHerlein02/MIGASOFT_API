using BizArticulos.Commands;
using BizArticulos.Domain;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Interfaces;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>
/// Modificación del artículo y sincronización de sus códigos en una transacción, protegida por el RowVersion
/// del artículo. Devuelve el estado nuevo.
/// </summary>
public class UpdateArticuloUseCase(
    IUnitOfWork unitOfWork,
    IArticuloRepository articuloRepository,
    IReferenciasArticulo referencias)
{
    public async Task<Result<ArticuloDetalle>> ExecuteAsync(ModificacionArticuloCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<ArticuloDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result<ArticuloDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Estado actual: dice qué códigos son de este artículo y qué cambió. 404 si no existe o está borrado.
        var actual = await articuloRepository.GetDetalleAsync(comando.ArticuloId, ct);
        if (!actual.IsSuccess)
            return actual;

        var anterior = actual.Value!.Articulo;
        var datos = ReglasArticulo.Normalizar(comando.Datos);

        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasArticulo.ValidarPertenencia(
            actual.Value.Codigos.Select(c => c.Id), datos.Codigos.Select(c => c.Id)));
        notificacion.Agregar(ReglasArticulo.ValidarDatos(datos));

        // Quien no manda el tratamiento no lo cambia: si no, un artículo exento volvería a gravado sin que nadie lo pida.
        var tratamiento = datos.TratamientoIVA ?? anterior.TratamientoIVA;
        notificacion.Agregar(ReglasArticulo.ValidarTratamiento(
            tratamiento, await referencias.GetPorcentajeAlicuotaAsync(datos.AlicuotaIVAId, ct)));

        if (await referencias.ExisteCodigoAsync(datos.Codigo, comando.ArticuloId, ct))
            notificacion.Agregar(Errors.Articulos.CodigoDuplicado);

        foreach (var codigo in await referencias.BuscarCodigosEnUsoAsync(
                     [.. datos.Codigos.Select(c => c.Codigo)], comando.ArticuloId, ct))
            notificacion.Agregar(Errors.Articulos.CodigoBarrasDuplicado(codigo));

        // Solo se valida lo que cambió: si una unidad se desactivó después, el artículo que ya la usa se sigue pudiendo editar.
        foreach (var referencia in await referencias.BuscarInexistentesAsync(
                     datos.ArticuloTipoId != anterior.ArticuloTipoId ? datos.ArticuloTipoId : null,
                     datos.UnidadMedidaId != anterior.UnidadMedidaId ? datos.UnidadMedidaId : null,
                     datos.AlicuotaIVAId != anterior.AlicuotaIVAId ? datos.AlicuotaIVAId : null, ct))
            notificacion.Agregar(Errors.Articulos.ReferenciaInexistente(referencia.Campo, referencia.Id));

        if (datos.UnidadMedidaId != anterior.UnidadMedidaId && await referencias.TieneMovimientosAsync(comando.ArticuloId, ct))
            notificacion.Agregar(Errors.Articulos.UnidadConMovimientos);

        if (anterior.ControlaStock && !datos.ControlaStock && await referencias.TieneStockAsync(comando.ArticuloId, ct))
            notificacion.Agregar(Errors.Articulos.DejarDeControlarConStock);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<ArticuloDetalle>();

        // Dos SaveChanges en el repositorio (bajas primero, por el índice único de los códigos): van en una transacción.
        var guardado = await unitOfWork.ExecuteInTransactionAsync(token => articuloRepository.UpdateAsync(
            comando.UserId, datos.ToArticulo(tratamiento, comando.ArticuloId, comando.RowVersion), datos.ToCodigos(), token), ct);

        // La UI necesita el RowVersion nuevo y los Id de los códigos insertados para seguir editando.
        return guardado.IsSuccess
            ? await articuloRepository.GetDetalleAsync(comando.ArticuloId, ct)
            : guardado.ToFailure<ArticuloDetalle>();
    }
}
