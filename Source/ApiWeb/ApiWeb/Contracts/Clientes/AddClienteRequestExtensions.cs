using BizClientes.Commands;
using BizClientes.Entities;

namespace ApiWeb.Contracts.Clientes;

public static class AddClienteRequestExtensions
{
    public static AltaClienteCommand ToCommand(this AddClienteRequest request) => new(
        request.UserId,
        new Cliente
        {
            Codigo = request.Codigo,
            CUIT = request.CUIT,
            RazonSocial = request.RazonSocial,
            NombreFantasia = request.NombreFantasia,
            CategoriaIVAId = request.CategoriaIVAId,
            FechaNacimiento = request.FechaNacimiento,
            Observaciones = request.Observaciones
        },
        [.. request.Direcciones.Select(d => new ClienteDireccion
        {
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
        [.. request.Contactos.Select(c => new ClienteContacto
        {
            TipoContactoId = c.TipoContactoId,
            Valor = c.Valor,
            EsPrincipal = c.EsPrincipal
        })],
        request.CuentaCorriente is null
            ? null
            : new CuentaCorrienteAlta(
                request.CuentaCorriente.MonedaId,
                request.CuentaCorriente.LimiteCredito,
                request.CuentaCorriente.Observaciones));
}
