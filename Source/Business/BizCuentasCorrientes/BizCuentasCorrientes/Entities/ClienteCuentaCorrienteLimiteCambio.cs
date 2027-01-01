namespace BizCuentasCorrientes.Entities;

/// <summary>Un cambio del límite de crédito de una cuenta. Solo inserción. Límite null = sin límite.</summary>
public class ClienteCuentaCorrienteLimiteCambio
{
    public int Id { get; init; }

    public int ClienteCuentaCorrienteId { get; init; }

    public decimal? LimiteAnterior { get; init; }

    public decimal? LimiteNuevo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
