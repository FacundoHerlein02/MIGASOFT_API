using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Cliente
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string CUIT { get; set; } = null!;

    public string RazonSocial { get; set; } = null!;

    public string? NombreFantasia { get; set; }

    public int CategoriaIVAId { get; set; }

    public DateOnly? FechaNacimiento { get; set; }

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

    public bool EsConsumidorFinal { get; set; }

    public virtual ICollection<AutorizacionVenta> AutorizacionVenta { get; set; } = new List<AutorizacionVenta>();

    public virtual CategoriaIVA CategoriaIVA { get; set; } = null!;

    public virtual ICollection<ChequeKardex> ChequeKardex { get; set; } = new List<ChequeKardex>();

    public virtual ICollection<ClienteContacto> ClienteContacto { get; set; } = new List<ClienteContacto>();

    public virtual ICollection<ClienteCuentaCorriente> ClienteCuentaCorriente { get; set; } = new List<ClienteCuentaCorriente>();

    public virtual ICollection<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizado { get; set; } = new List<ClienteCuentaCorrienteAutorizado>();

    public virtual ICollection<ClienteDireccion> ClienteDireccion { get; set; } = new List<ClienteDireccion>();

    public virtual ICollection<ClienteEnvaseSaldo> ClienteEnvaseSaldo { get; set; } = new List<ClienteEnvaseSaldo>();

    public virtual ICollection<ClienteListaPrecio> ClienteListaPrecio { get; set; } = new List<ClienteListaPrecio>();

    public virtual ICollection<Comprobante> Comprobante { get; set; } = new List<Comprobante>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<EnvaseKardex> EnvaseKardex { get; set; } = new List<EnvaseKardex>();

    public virtual ICollection<Sucursal> Sucursal { get; set; } = new List<Sucursal>();

    public virtual Usuario? UpdatedUser { get; set; }
}
