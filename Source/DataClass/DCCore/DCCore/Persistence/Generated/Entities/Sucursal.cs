using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Sucursal
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public string Prefijo { get; set; } = null!;

    public int? PuntoVentaId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public int? ClienteConsumidorFinalId { get; set; }

    public virtual ICollection<ArticuloKardex> ArticuloKardex { get; set; } = new List<ArticuloKardex>();

    public virtual ICollection<ArticuloStock> ArticuloStock { get; set; } = new List<ArticuloStock>();

    public virtual Cliente? ClienteConsumidorFinal { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<Documento> Documento { get; set; } = new List<Documento>();

    public virtual ICollection<EnvaseKardex> EnvaseKardex { get; set; } = new List<EnvaseKardex>();

    public virtual ICollection<EnvaseStock> EnvaseStock { get; set; } = new List<EnvaseStock>();

    public virtual PuntoVenta? PuntoVenta { get; set; }

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumerica { get; set; } = new List<SecuenciaNumerica>();

    public virtual Usuario? UpdatedUser { get; set; }
}
