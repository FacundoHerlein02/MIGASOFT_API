using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ClienteContacto
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int TipoContactoId { get; set; }

    public string Valor { get; set; } = null!;

    public string ValorNormalizado { get; set; } = null!;

    public bool EsPrincipal { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual TipoContacto TipoContacto { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
