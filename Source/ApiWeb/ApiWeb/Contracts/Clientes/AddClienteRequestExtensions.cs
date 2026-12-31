using BizClientes.Commands;
using BizClientes.Entities;

namespace ApiWeb.Contracts.Clientes;

public static class AddClienteRequestExtensions
{
    public static AltaClienteCommand ToCommand(this AddClienteRequest request, int usuarioId) => new(
        usuarioId,
        new Cliente
        {
            Codigo = request.Codigo,
            CUIT = request.CUIT,
            RazonSocial = request.RazonSocial,
            NombreFantasia = request.NombreFantasia,
            CategoriaIVAId = request.CategoriaIVAId,
            EsConsumidorFinal = request.EsConsumidorFinal,
            FechaNacimiento = request.FechaNacimiento,
            Observaciones = request.Observaciones
        },
        // Mapeo compartido con la modificación. El alta ignora el Id: el repositorio siempre inserta filas nuevas.
        [.. request.Direcciones.Select(d => d.ToEntity())],
        [.. request.Contactos.Select(c => c.ToEntity())],
        request.CuentaCorriente is null
            ? null
            : new CuentaCorrienteAlta(
                request.CuentaCorriente.MonedaId,
                request.CuentaCorriente.LimiteCredito,
                request.CuentaCorriente.Observaciones));
}
