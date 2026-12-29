namespace ApiWeb.Contracts.Clientes;

/// <summary>Tipo de contacto de un cliente. Formato dice cómo se valida el valor: EMAIL, TELEFONO, WEB o TEXTO.</summary>
public sealed record TipoContactoDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }
    public required string Formato { get; init; }
}
