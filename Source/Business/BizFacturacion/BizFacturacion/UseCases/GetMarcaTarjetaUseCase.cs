using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Una marca de tarjeta sin baja, activa o no.</summary>
public class GetMarcaTarjetaUseCase(IMarcaTarjetaRepository marcas)
{
    public Task<Result<MarcaTarjeta>> ExecuteAsync(int id, CancellationToken ct) => marcas.GetByIdAsync(id, ct);
}
