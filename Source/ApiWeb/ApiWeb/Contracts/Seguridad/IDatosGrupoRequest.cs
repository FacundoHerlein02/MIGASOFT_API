namespace ApiWeb.Contracts.Seguridad;

/// <summary>Lo común al alta y a la modificación de un grupo, para validarlo una sola vez.</summary>
public interface IDatosGrupoRequest
{
    string Nombre { get; }
    string? Descripcion { get; }
    IReadOnlyList<int> PermisoIds { get; }
}
