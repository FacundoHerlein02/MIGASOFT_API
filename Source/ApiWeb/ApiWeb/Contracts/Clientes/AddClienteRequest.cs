namespace ApiWeb.Contracts.Clientes;

/// <summary>
/// JSON que manda la UI para dar de alta un cliente con sus direcciones, contactos y,
/// opcionalmente, su cuenta corriente.
/// Los valores por defecto (cadena vacía, lista vacía) hacen que el JSON siempre se deserialice:
/// así los faltantes los reporta FluentValidation, con el campo exacto, en lugar de fallar al deserializar.
/// </summary>
public sealed record AddClienteRequest : IDatosClienteRequest
{
    public string Codigo { get; init; } = string.Empty;

    public string CUIT { get; init; } = string.Empty;

    public string RazonSocial { get; init; } = string.Empty;

    public string? NombreFantasia { get; init; }

    public int CategoriaIVAId { get; init; }

    /// <summary>
    /// true = cliente fijo para vender a quien no da sus datos, de categoría Consumidor Final y sin cuenta corriente. Se carga
    /// con el CUIT de la empresa, que es solo interno y se puede repetir entre ellos. Cada sucursal dice cuál usa.
    /// </summary>
    public bool EsConsumidorFinal { get; init; }

    public DateOnly? FechaNacimiento { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>Al menos una. Lo valida FluentValidation y también el dominio.</summary>
    public IReadOnlyList<DireccionRequest> Direcciones { get; init; } = [];

    /// <summary>Puede venir vacía.</summary>
    public IReadOnlyList<ContactoRequest> Contactos { get; init; } = [];

    /// <summary>null = no crear cuenta corriente; con datos = crearla con el cliente como titular.</summary>
    public CuentaCorrienteRequest? CuentaCorriente { get; init; }
}
