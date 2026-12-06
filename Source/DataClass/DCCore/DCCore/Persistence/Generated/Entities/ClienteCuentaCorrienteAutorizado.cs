using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ClienteCuentaCorrienteAutorizado
{
    public int Id { get; set; }

    public int ClienteCuentaCorrienteId { get; set; }

    public int ClienteId { get; set; }

    public string? Observaciones { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ClienteCuentaCorriente ClienteCuentaCorriente { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Usuario? UpdatedUser { get; set; }
}
