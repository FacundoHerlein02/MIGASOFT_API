using ApiWeb.Contracts.Clientes;
using BizClientes.QueryResults;

namespace ApiWeb.Presenters.Clientes;

/// <summary>
/// Traduce el detalle del cliente al contrato JSON. Es una función pura de un solo objeto, por eso es estática
/// y la usa el controller (IPresenter está pensado para listas que presenta el propio caso de uso).
/// </summary>
public static class ClienteDetallePresenter
{
    public static ClienteDetalleDTO Present(ClienteDetalle detalle)
    {
        var cliente = detalle.Cliente;

        return new ClienteDetalleDTO
        {
            Id = cliente.Id,
            Codigo = cliente.Codigo,
            CUIT = cliente.CUIT,
            RazonSocial = cliente.RazonSocial,
            NombreFantasia = cliente.NombreFantasia,
            CategoriaIVAId = cliente.CategoriaIVAId,
            EsConsumidorFinal = cliente.EsConsumidorFinal,
            FechaNacimiento = cliente.FechaNacimiento,
            Observaciones = cliente.Observaciones,
            Activo = cliente.Activo,
            RowVersion = cliente.RowVersion,
            Direcciones = [.. detalle.Direcciones.Select(d => new DireccionDTO
            {
                Id = d.Id,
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
            })],
            Contactos = [.. detalle.Contactos.Select(c => new ContactoDTO
            {
                Id = c.Id,
                TipoContactoId = c.TipoContactoId,
                Valor = c.Valor,
                EsPrincipal = c.EsPrincipal
            })],
            CuentasCorrientes = [.. detalle.CuentasCorrientes.Select(cc => new CuentaCorrienteDTO
            {
                Id = cc.Id,
                MonedaId = cc.MonedaId,
                LimiteCredito = cc.LimiteCredito,
                Observaciones = cc.Observaciones,
                Activo = cc.Activo,
                RowVersion = cc.RowVersion
            })]
        };
    }
}
