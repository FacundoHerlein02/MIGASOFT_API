using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Banco
{
    public int Id { get; set; }

    public short? CodigoBCRA { get; set; }

    public string Descripcion { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual ICollection<Cheque> Cheque { get; set; } = new List<Cheque>();

    public virtual ICollection<ChequeKardex> ChequeKardex { get; set; } = new List<ChequeKardex>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Usuario? UpdatedUser { get; set; }
}
