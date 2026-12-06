namespace ApiWeb.Contracts.Seguridad;

/// <summary>Excepción individual a los permisos de los grupos: permitido = true lo da, false lo quita (el denegar gana).</summary>
public sealed record ExcepcionPermisoRequest
{
    public int PermisoId { get; init; }

    public bool Permitido { get; init; }
}
