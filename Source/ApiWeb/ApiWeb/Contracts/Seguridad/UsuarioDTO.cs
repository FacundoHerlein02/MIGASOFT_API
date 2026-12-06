namespace ApiWeb.Contracts.Seguridad;

/// <summary>Usuario con sus grupos y sus excepciones, para el ABM. Nunca lleva la clave ni nada que sirva para ingresar.</summary>
public sealed record UsuarioDTO
{
    public required int Id { get; init; }
    public required string NombreUsuario { get; init; }
    public required string Nombre { get; init; }
    public required string Apellido { get; init; }
    public required string? Email { get; init; }
    public required bool Activo { get; init; }

    /// <summary>El usuario técnico del sistema (Id 1): no se modifica ni se da de baja.</summary>
    public required bool EsSistema { get; init; }

    /// <summary>false = todavía no tiene clave: no puede ingresar.</summary>
    public required bool TieneClave { get; init; }

    public required bool DebeCambiarClave { get; init; }
    public required DateTime? BloqueadoHastaDateUtc { get; init; }
    public required DateTime? UltimoIngresoDateUtc { get; init; }
    public required IReadOnlyList<GrupoAsignadoDTO> Grupos { get; init; }
    public required IReadOnlyList<ExcepcionAsignadaDTO> Excepciones { get; init; }

    /// <summary>Versión del usuario (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }
}

/// <summary>Grupo al que pertenece un usuario.</summary>
public sealed record GrupoAsignadoDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
}

/// <summary>Excepción individual de un usuario: permitido = true se lo da, false se lo quita.</summary>
public sealed record ExcepcionAsignadaDTO
{
    public required int PermisoId { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required bool Permitido { get; init; }
}
