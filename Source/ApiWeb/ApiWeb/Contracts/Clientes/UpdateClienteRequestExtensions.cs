using BizClientes.Commands;
using BizClientes.Entities;

namespace ApiWeb.Contracts.Clientes;

public static class UpdateClienteRequestExtensions
{
    /// <summary>El Id del cliente viene de la ruta, no del body.</summary>
    public static ModificacionClienteCommand ToCommand(this UpdateClienteRequest request, int usuarioId, int clienteId) => new(
        usuarioId,
        new Cliente
        {
            Id = clienteId,
            Codigo = request.Codigo,
            CUIT = request.CUIT,
            RazonSocial = request.RazonSocial,
            NombreFantasia = request.NombreFantasia,
            CategoriaIVAId = request.CategoriaIVAId,
            FechaNacimiento = request.FechaNacimiento,
            Observaciones = request.Observaciones,
            Activo = request.Activo,
            RowVersion = request.RowVersion
        },
        [.. request.Direcciones.Select(d => d.ToEntity())],
        [.. request.Contactos.Select(c => c.ToEntity())],
        [.. request.CuentasCorrientes.Select(cc =>
            new CuentaCorrienteModificacion(cc.Id, cc.RowVersion, cc.LimiteCredito, cc.Observaciones, cc.Activo))],
        request.EsConsumidorFinal);
}