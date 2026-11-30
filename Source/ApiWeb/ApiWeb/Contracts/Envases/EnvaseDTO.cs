namespace ApiWeb.Contracts.Envases;

/// <summary>Envase tal como lo ve la UI. Sin campos de auditoría.</summary>
public sealed record EnvaseDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    /// <summary>Versión de la fila (base64 en el JSON). La UI la devuelve sin tocar en el PUT.</summary>
    public required byte[] RowVersion { get; init; }
}
