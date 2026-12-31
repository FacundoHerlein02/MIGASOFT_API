using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>
/// Alta de un plan. Propio hay uno solo por cantidad de cuotas: el cliente elige las cuotas y de ahí sale el interés. De una
/// tarjeta puede haber varios. Las cuotas son mensuales y la primera vence al mes de la compra.
/// </summary>
public class AddPlanFinanciacionUseCase(IPlanFinanciacionRepository planes)
{
    private const string CampoMarca = "la marca de tarjeta";
    private const short UnMes = 1;

    public async Task<Result<PlanFinanciacion>> ExecuteAsync(AltaPlanFinanciacionCommand comando, CancellationToken ct)
    {
        var descripcion = comando.Descripcion.Trim();

        var notificacion = new Notificacion();
        if (comando.MarcaTarjetaId is { } marcaId && !await planes.ExisteMarcaActivaAsync(marcaId, ct))
            notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente(CampoMarca, marcaId));
        if (await planes.ExisteDescripcionAsync(descripcion, excluirId: null, ct))
            notificacion.Agregar(Errors.Facturacion.PlanDescripcionEnUso);
        if (comando.MarcaTarjetaId is null && await planes.ExistePropioConCuotasAsync(comando.CantidadCuotas, ct))
            notificacion.Agregar(Errors.Facturacion.PlanCuotasEnUso);
        if (notificacion.TieneErrores)
            return notificacion.ToFailure<PlanFinanciacion>();

        // Si dos altas iguales llegan a la vez, los índices únicos frenan la segunda y el repositorio devuelve 409.
        return await planes.AddAsync(new PlanFinanciacion
        {
            Descripcion = descripcion,
            MarcaTarjetaId = comando.MarcaTarjetaId,
            CantidadCuotas = comando.CantidadCuotas,
            Coeficiente = comando.Coeficiente,
            MesesPrimerVencimiento = UnMes,
            MesesEntreVencimientos = UnMes,
            Activo = true,
            CreateUserId = comando.UserId
        }, ct);
    }
}
