using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class UsuarioSesion
{
    public long Id { get; set; }

    public int UsuarioId { get; set; }

    public byte[] RefreshTokenHash { get; set; } = null!;

    public Guid FamiliaId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public DateTime ExpiraDateUtc { get; set; }

    public DateTime? UsadoDateUtc { get; set; }

    public DateTime? RevocadoDateUtc { get; set; }

    public string? MotivoRevocacion { get; set; }

    public string? Ip { get; set; }

    public string? Cliente { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
