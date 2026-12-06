using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ArticuloKardex
{
    public int Id { get; set; }

    public int DocumentoId { get; set; }

    public short DocumentoLinea { get; set; }

    public int ArticuloId { get; set; }

    public int SucursalId { get; set; }

    public string Impacto { get; set; } = null!;

    public DateTime FechaMovimiento { get; set; }

    public decimal Cantidad { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Documento Documento { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;
}
