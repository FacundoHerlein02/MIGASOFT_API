using BizClientes.Entities;
using BizCore.Interfaces;
using DCCore.Models;

namespace DCClientes.Mappers
{
    public class ClienteMapper :
       IMapper<Cliente, ClienteModel>,
       IMapper<ClienteModel, Cliente>
    {
        public ClienteModel Map(Cliente entity) => new()
        {
            Id = entity.Id,
            CUIT = entity.CUIT,
            RazonSocial = entity.RazonSocial,
            IdDireccion = entity.IdDireccion,
            IdCategoriaIVA = entity.IdCategoriaIVA,
            FechaNacimiento = entity.FechaNacimiento,
            Mail=entity.Mail,
            Telefono = entity.Telefono,
            Activo = entity.Activo,
            CreateUserId = entity.CreateUserId,
            CreatedDateUtc = entity.CreatedDateUtc,
            UpdatedUserId = entity.UpdatedUserId,
            UpdatedDateUtc = entity.UpdatedDateUtc
    };

        public Cliente Map(ClienteModel model) => new()
        {
            Id = model.Id,
            CUIT = model.CUIT,
            RazonSocial = model.RazonSocial,
            IdDireccion = model.IdDireccion,
            IdCategoriaIVA = model.IdCategoriaIVA,
            FechaNacimiento= model.FechaNacimiento,
            Mail = model.Mail,
            Telefono= model.Telefono,            
            Activo = model.Activo,
            CreateUserId = model.CreateUserId,
            CreatedDateUtc = model.CreatedDateUtc,
            UpdatedUserId = model.UpdatedUserId,
            UpdatedDateUtc = model.UpdatedDateUtc
        };
    }
}
