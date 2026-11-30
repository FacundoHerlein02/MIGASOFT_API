using BizClientes.Entities;

namespace ApiWeb.Contracts.Clientes;

/// <summary>Traducción de las filas hijas del request a entidades, compartida por el alta y la modificación.</summary>
public static class ClienteRequestMappings
{
    public static ClienteDireccion ToEntity(this DireccionRequest d) => new()
    {
        Id = d.Id ?? 0,
        TipoDireccionId = d.TipoDireccionId,
        Calle = d.Calle,
        Numero = d.Numero,
        Piso = d.Piso,
        Depto = d.Depto,
        Torre = d.Torre,
        Sector = d.Sector,
        Manzana = d.Manzana,
        CodigoPostal = d.CodigoPostal,
        LocalidadId = d.LocalidadId,
        Observaciones = d.Observaciones,
        EsPrincipal = d.EsPrincipal
    };

    public static ClienteContacto ToEntity(this ContactoRequest c) => new()
    {
        Id = c.Id ?? 0,
        TipoContactoId = c.TipoContactoId,
        Valor = c.Valor,
        EsPrincipal = c.EsPrincipal
    };
}