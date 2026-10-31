using Microsoft.EntityFrameworkCore;
using BizCore.Interfaces;
using BizClientes.Entities;
using DCCore;
using DCCore.Models;
using BizCore.Results;
namespace DCClientes.Repository
{
    public class ClienteRepository : IGenericRepository<Cliente>,IGenericBrowseRepository<Cliente>
    {
        private readonly AppDbContext _dbContext;
        private readonly IMapper<Cliente,ClienteModel> _mapperToModel;
        private readonly IMapper<ClienteModel,Cliente> _mapperToEntity;
        public ClienteRepository(AppDbContext dbContext, 
                                IMapper<Cliente, ClienteModel> mapperToModel,
                                IMapper<ClienteModel, Cliente> mapperToEntity)
        {
            _dbContext = dbContext;
            _mapperToModel = mapperToModel;
            _mapperToEntity = mapperToEntity;
        }
        
        public async Task<Result<Cliente>> AddAsync(Cliente cliente, CancellationToken ct)
        {
            var model = _mapperToModel.Map(cliente);

            _dbContext.Clientes.Add(model);
            await _dbContext.SaveChangesAsync(ct);

            return Result<Cliente>.Success(_mapperToEntity.Map(model));
        }

        public async Task<IEnumerable<Cliente>> BrowseAsync(string text, int limit,CancellationToken ct)
        {
            var response = await _dbContext.Clientes
                .Where(c=> c.RazonSocial.Contains(text) || c.CUIT.Contains(text))
                .OrderBy(c=>c.RazonSocial)
                .Take(limit)
                .Select(c=> new Cliente
                {
                    Id = c.Id,
                    CUIT = c.CUIT,
                    RazonSocial = c.RazonSocial
                })
                .ToArrayAsync(ct);          

            return response;
        }
       
        public async Task<Result<Cliente>> UpdateAsync(Cliente cliente, CancellationToken ct)
        {
            var existente = await _dbContext.Clientes.FindAsync(new object[] { cliente.Id }, ct);

            if (existente is null)
                return Result<Cliente>.Failure(Errors.Clientes.NoEncontrado);

            // Solo lo que el PUT puede cambiar. Lo que no está acá, no se toca.
            existente.CUIT = cliente.CUIT;
            existente.RazonSocial = cliente.RazonSocial;
            existente.IdDireccion = cliente.IdDireccion;
            existente.IdCategoriaIVA = cliente.IdCategoriaIVA;
            existente.Mail = cliente.Mail;
            existente.Telefono = cliente.Telefono;
            existente.FechaNacimiento = cliente.FechaNacimiento;
            existente.Activo = cliente.Activo;
            existente.UpdatedUserId = cliente.UpdatedUserId;
            existente.UpdatedDateUtc = cliente.UpdatedDateUtc;  // lo setea el UseCase

            await _dbContext.SaveChangesAsync(ct);
            return Result<Cliente>.Success(_mapperToEntity.Map(existente));
        }
    }
}
