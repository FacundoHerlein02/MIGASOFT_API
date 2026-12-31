using BizArticulos.Commands;
using BizArticulos.Domain;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;
using BizImpuestos.Domain;

namespace BizArticulos.UseCases;

/// <summary>Alta de un artículo con sus códigos. Devuelve el artículo guardado, con los Id de sus códigos.</summary>
public class AddArticuloUseCase(IArticuloRepository articuloRepository, IReferenciasArticulo referencias)
{
    public async Task<Result<ArticuloDetalle>> ExecuteAsync(AltaArticuloCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<ArticuloDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        // Normaliza antes de buscar duplicados, para comparar igual que lo guardado.
        var datos = ReglasArticulo.Normalizar(comando.Datos);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasArticulo.ValidarDatos(datos));

        var tratamiento = datos.TratamientoIVA ?? TratamientosIVA.Gravado;
        notificacion.Agregar(ReglasArticulo.ValidarTratamiento(
            tratamiento, await referencias.GetPorcentajeAlicuotaAsync(datos.AlicuotaIVAId, ct)));

        // En el alta no hay artículo propio que excluir: cualquier coincidencia es un duplicado.
        if (await referencias.ExisteCodigoAsync(datos.Codigo, excluirArticuloId: null, ct))
            notificacion.Agregar(Errors.Articulos.CodigoDuplicado);

        foreach (var codigo in await referencias.BuscarCodigosEnUsoAsync(
                     [.. datos.Codigos.Select(c => c.Codigo)], excluirArticuloId: null, ct))
            notificacion.Agregar(Errors.Articulos.CodigoBarrasDuplicado(codigo));

        foreach (var referencia in await referencias.BuscarInexistentesAsync(
                     datos.ArticuloTipoId, datos.UnidadMedidaId, datos.AlicuotaIVAId, ct))
            notificacion.Agregar(Errors.Articulos.ReferenciaInexistente(referencia.Campo, referencia.Id));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<ArticuloDetalle>();

        // Un único SaveChanges: si dos altas iguales llegan a la vez, el índice único frena la segunda (409).
        var alta = await articuloRepository.AddAsync(comando.UserId, datos.ToArticulo(tratamiento), datos.ToCodigos(), ct);

        // La UI necesita el RowVersion y los Id de los códigos para seguir editando.
        return alta.IsSuccess
            ? await articuloRepository.GetDetalleAsync(alta.Value, ct)
            : alta.ToFailure<ArticuloDetalle>();
    }
}
