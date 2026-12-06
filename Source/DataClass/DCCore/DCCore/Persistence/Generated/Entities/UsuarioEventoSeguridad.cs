using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class UsuarioEventoSeguridad
{
    public long Id { get; set; }

    public int? UsuarioId { get; set; }

    public string Tipo { get; set; } = null!;

    public DateTime EventoDateUtc { get; set; }

    public string? Ip { get; set; }

    public int? ActorUserId { get; set; }

    public string? Detalle { get; set; }

    public virtual Usuario? ActorUser { get; set; }

    public virtual Usuario? Usuario { get; set; }
}
