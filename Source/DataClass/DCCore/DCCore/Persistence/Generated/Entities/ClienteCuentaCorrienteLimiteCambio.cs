using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ClienteCuentaCorrienteLimiteCambio
{
    public int Id { get; set; }

    public int ClienteCuentaCorrienteId { get; set; }

    public decimal? LimiteAnterior { get; set; }

    public decimal? LimiteNuevo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual ClienteCuentaCorriente ClienteCuentaCorriente { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;
}
