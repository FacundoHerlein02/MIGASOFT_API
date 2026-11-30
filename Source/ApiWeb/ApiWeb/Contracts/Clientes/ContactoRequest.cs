namespace ApiWeb.Contracts.Clientes;

/// <summary>Un contacto del cliente (mail, teléfono, web, etc.) dentro de <see cref="AddClienteRequest"/>.</summary>
public sealed record ContactoRequest
{
    /// <summary>null = fila nueva. En la modificación identifica la fila existente; en el alta se ignora.</summary>
    public int? Id { get; init; }
    public int TipoContactoId { get; init; }

    /// <summary>El valor tal como lo cargó el usuario. La versión normalizada la calcula el dominio.</summary>
    public string Valor { get; init; } = string.Empty;

    /// <summary>Uno principal por tipo de contacto. Si no se marca ninguno, el dominio marca el primero.</summary>
    public bool EsPrincipal { get; init; }
}
