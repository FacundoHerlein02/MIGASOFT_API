using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Marcas de tarjeta sin baja. Las inactivas se piden aparte, para administrarlas.</summary>
public class GetMarcasTarjetaUseCase(IMarcaTarjetaRepository marcas)
{
    public async Task<Result<IReadOnlyList<MarcaTarjeta>>> ExecuteAsync(bool incluirInactivas, CancellationToken ct) =>
        Result<IReadOnlyList<MarcaTarjeta>>.Success(await marcas.GetAllAsync(incluirInactivas, ct));
}
