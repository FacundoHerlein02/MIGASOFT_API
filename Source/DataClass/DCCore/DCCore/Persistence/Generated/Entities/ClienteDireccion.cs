using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ClienteDireccion
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int TipoDireccionId { get; set; }

    public string Calle { get; set; } = null!;

    public string Numero { get; set; } = null!;

    public string? Piso { get; set; }

    public string? Depto { get; set; }

    public string? Torre { get; set; }

    public string? Sector { get; set; }

    public string? Manzana { get; set; }

    public string CodigoPostal { get; set; } = null!;

    public int LocalidadId { get; set; }

    public string? Observaciones { get; set; }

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

    public virtual Localidad Localidad { get; set; } = null!;

    public virtual TipoDireccion TipoDireccion { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
