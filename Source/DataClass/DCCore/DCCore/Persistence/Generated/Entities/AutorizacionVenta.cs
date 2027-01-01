using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class AutorizacionVenta
{
    public int Id { get; set; }

    public string Motivo { get; set; } = null!;

    public int ClienteId { get; set; }

    public byte[] CodigoHash { get; set; } = null!;

    public decimal? ImporteMaximo { get; set; }

    public decimal? PorcentajeMaximo { get; set; }

    public DateTime ExpiraDateUtc { get; set; }

    public short IntentosFallidos { get; set; }

    public string? Observaciones { get; set; }

    public int? ComprobanteId { get; set; }

    public int? UsadoUserId { get; set; }

    public DateTime? UsadoDateUtc { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? ClienteCuentaCorrienteId { get; set; }

    public decimal? ImporteUsado { get; set; }

    public decimal? PorcentajeUsado { get; set; }

    public int? AnuladoUserId { get; set; }

    public DateTime? AnuladoDateUtc { get; set; }

    public virtual Usuario? AnuladoUser { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ClienteCuentaCorriente? ClienteCuentaCorriente { get; set; }

    public virtual Comprobante? Comprobante { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? UsadoUser { get; set; }
}
