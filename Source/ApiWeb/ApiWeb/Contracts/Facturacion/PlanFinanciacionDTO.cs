namespace ApiWeb.Contracts.Facturacion;

/// <summary>Plan de financiación: en cuántas cuotas mensuales se paga y con qué interés.</summary>
public sealed record PlanFinanciacionDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }

    /// <summary>null = plan propio, para cuenta corriente. Con valor, un plan de esa tarjeta.</summary>
    public required int? MarcaTarjetaId { get; init; }

    public required int CantidadCuotas { get; init; }

    /// <summary>Por cuánto se multiplica el importe financiado: 1 = sin interés, 1.15 = 15 % más.</summary>
    public required decimal Coeficiente { get; init; }

    public required bool Activo { get; init; }

    /// <summary>Se devuelve tal cual al modificarlo o darlo de baja.</summary>
    public required byte[] RowVersion { get; init; }
}
