using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizCore.Results;
using BizDocumentos.Domain;

namespace BizArticulos.UseCases;

/// <summary>
/// Servicio reutilizable, sin endpoint propio: registra en el kardex y en el stock las líneas de un documento.
/// Lo llaman los casos de uso que mueven mercadería (ajustes, transferencias, ventas, compras) dentro de su propia
/// transacción. Las reglas de cada origen (qué artículos se pueden mover) las valida quien lo llama.
/// </summary>
public class RegistradorStock(IStockRepository stockRepository)
{
    public async Task<Result> RegistrarAsync(int userId, MovimientoStock movimiento, CancellationToken ct)
    {
        // Datos que arma el código, no el usuario: si vienen mal es un error de programación.
        if (movimiento.Impacto is not (ImpactosStock.Suma or ImpactosStock.Resta))
            throw new ArgumentException($"Impacto de stock inválido: '{movimiento.Impacto}'.", nameof(movimiento));

        if (movimiento.Lineas.Count == 0 || movimiento.Lineas.Any(l => l.Cantidad <= 0))
            throw new ArgumentException("El movimiento necesita líneas con cantidad positiva.", nameof(movimiento));

        var sinStock = await stockRepository.RegistrarAsync(userId, movimiento, ct);

        return sinStock is null
            ? Result.Success()
            : Result.Failure(Errors.Articulos.StockInsuficiente(sinStock.Codigo, sinStock.Descripcion));
    }
}
