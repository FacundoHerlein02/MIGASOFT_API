using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ComprobanteCAE
{
    public int Id { get; set; }

    public int ComprobanteId { get; set; }

    public string TipoAutorizacion { get; set; } = null!;

    public bool Aprobado { get; set; }

    public string? CodigoResultado { get; set; }

    public string? CAE { get; set; }

    public DateOnly? CAEVencimiento { get; set; }

    public string? Observaciones { get; set; }

    public string? SolicitudXml { get; set; }

    public string? RespuestaXml { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Comprobante Comprobante { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;
}
