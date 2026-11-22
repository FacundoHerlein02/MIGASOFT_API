using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Domain;
using BizEnvases.Entities;
using BizEnvases.Interfaces;

namespace BizEnvases.UseCases;

/// <summary>
/// Registra un lote de movimientos de kardex: valida los tipos, calcula los deltas con las reglas
/// del dominio y le pide al repositorio que los aplique en una sola transacción.
/// </summary>
public class AddMovimientoEnvaseKardexUseCase(
    IEnvaseKardexRepository kardexRepository,
    IReadOnlyRepository<EnvaseKardexTipoMov, string> tiposMovimientoRepository)
{
    public async Task<Result> ExecuteAsync(int userId, IEnumerable<EnvaseKardex> movimientos, CancellationToken ct)
    {
        var lista = movimientos.ToList();

        if (lista.Any(m => m is null))
            return Result.Failure(Errors.Generales.ArgumentoInvalido(
                "La lista de movimientos contiene un elemento nulo."));

        // Impacto ('S'/'R') de cada tipo de movimiento, indexado por su Id.
        var tiposMovimiento = await tiposMovimientoRepository.GetAllAsync(ct);
        var impactoPorTipo = tiposMovimiento.ToDictionary(t => t.Id, t => t.Impacto);

        // Un tipo inexistente o con impacto inválido corta todo el lote.
        if (lista.Any(m => !ImpactoMovimiento.EsValido(impactoPorTipo.GetValueOrDefault(m.TipoMovimientoId))))
            return Result.Failure(Errors.Envases.TipoMovimientoImpactoInvalido);

        // El repositorio informa qué pasó; acá se traduce a un error de negocio.
        var resultado = await kardexRepository.RegistrarMovimientosAsync(
            userId,
            lista,
            MovimientosKardex.CalcularDeltasStock(lista, impactoPorTipo),
            MovimientosKardex.CalcularDeltasSaldo(lista, impactoPorTipo),
            ct);

        return resultado switch
        {
            ResultadoRegistroKardex.Registrado => Result.Success(),
            ResultadoRegistroKardex.StockNegativo => Result.Failure(Errors.Envases.StockNegativo),
            ResultadoRegistroKardex.StockInsuficiente => Result.Failure(Errors.Envases.StockInsuficiente),
            ResultadoRegistroKardex.SaldoClienteAFavor => Result.Failure(Errors.Envases.SaldoClienteAFavor),
            ResultadoRegistroKardex.ClienteNoAdeuda => Result.Failure(Errors.Envases.ClienteNoAdeuda),
            _ => Result.Failure(Errors.Generales.Inesperado)
        };
    }
}
