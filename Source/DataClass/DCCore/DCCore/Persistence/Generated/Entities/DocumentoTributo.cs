using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class DocumentoTributo
{
    public int Id { get; set; }

    public int DocumentoId { get; set; }

    public int TipoTributoId { get; set; }

    public int? ProvinciaId { get; set; }

    public string Descripcion { get; set; } = null!;

    public decimal BaseImponible { get; set; }

    public decimal Alicuota { get; set; }

    public decimal Importe { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Documento Documento { get; set; } = null!;

    public virtual Provincia? Provincia { get; set; }

    public virtual TipoTributo TipoTributo { get; set; } = null!;
}
