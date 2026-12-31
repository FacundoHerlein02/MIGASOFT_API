namespace ApiWeb.Contracts.Facturacion;

/// <summary>Alta de un plan de financiación. Nace activo, y la tarjeta, las cuotas y el interés no cambian después.</summary>
public sealed record AddPlanFinanciacionRequest
{
    /// <summary>Única entre los planes vigentes, sin distinguir mayúsculas.</summary>
    public string Descripcion { get; init; } = string.Empty;

    /// <summary>La tarjeta del plan. Sin él, es un plan propio para cuenta corriente.</summary>
    public int? MarcaTarjetaId { get; init; }

    /// <summary>De 1 a 60. Propio hay un solo plan por cantidad de cuotas.</summary>
    public int CantidadCuotas { get; init; }

    /// <summary>Obligatorio, de 1 a 10 con hasta 6 decimales: 1 = sin interés, 1.15 = 15 % más.</summary>
    public decimal? Coeficiente { get; init; }
}
