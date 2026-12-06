using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class EnvaseKardex
{
    public int Id { get; set; }

    public int? ClienteId { get; set; }

    public int EnvaseId { get; set; }

    public int SucursalId { get; set; }

    public string TipoMovimientoId { get; set; } = null!;

    public DateTime FechaMovimiento { get; set; }

    public int Cantidad { get; set; }

    public string? Observaciones { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Cliente? Cliente { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Envase Envase { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual EnvaseKardexTipoMov TipoMovimiento { get; set; } = null!;
}
