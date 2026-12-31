using BizCore.Results;
using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;

namespace BizFacturacion.UseCases;

/// <summary>Un comprobante con sus renglones, pagos e impuestos.</summary>
public class GetComprobanteUseCase(IComprobanteRepository comprobantes)
{
    public async Task<Result<ComprobanteConsultado>> ExecuteAsync(int id, CancellationToken ct) =>
        await comprobantes.GetDetalleAsync(id, ct) is { } comprobante
            ? Result<ComprobanteConsultado>.Success(comprobante)
            : Result<ComprobanteConsultado>.Failure(Errors.Facturacion.ComprobanteNoEncontrado);
}
