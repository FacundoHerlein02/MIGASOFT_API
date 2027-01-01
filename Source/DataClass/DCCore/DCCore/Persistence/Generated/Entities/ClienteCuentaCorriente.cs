using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ClienteCuentaCorriente
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int MonedaId { get; set; }

    public decimal? LimiteCredito { get; set; }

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

    public virtual ICollection<AutorizacionVenta> AutorizacionVenta { get; set; } = new List<AutorizacionVenta>();

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ICollection<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizado { get; set; } = new List<ClienteCuentaCorrienteAutorizado>();

    public virtual ICollection<ClienteCuentaCorrienteLimiteCambio> ClienteCuentaCorrienteLimiteCambio { get; set; } = new List<ClienteCuentaCorrienteLimiteCambio>();

    public virtual ICollection<Comprobante> Comprobante { get; set; } = new List<Comprobante>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
