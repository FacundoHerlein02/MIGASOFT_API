using Microsoft.EntityFrameworkCore;
using BizCore.Interfaces;
using BizClientes.Entities;
using DCCore.Persistence.Generated;
using Models = DCCore.Persistence.Generated.Entities;
using BizCore.Results;
namespace DCClientes.Repository
{
    public class ClienteRepository : IGenericRepository<Cliente>,IGenericBrowseRepository<Cliente>
    {
        private readonly AppDbContext _dbContext; 
        public ClienteRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;           
        }
        
        public async Task<Result<Cliente>> AddAsync(Cliente cliente, CancellationToken ct)
        {
            var model = new Models.Cliente()
            {
                Codigo = cliente.Codigo,
                CUIT = cliente.CUIT,
                RazonSocial = cliente.RazonSocial,
                CategoriaIVAId = cliente.CategoriaIVAId,
                FechaNacimiento = cliente.FechaNacimiento,
                Activo = cliente.Activo,
                CreateUserId = cliente.CreateUserId,
                CreatedDateUtc = cliente.CreatedDateUtc
            };


            _dbContext.Cliente.Add(model);
            await _dbContext.SaveChangesAsync(ct);

            return Result<Cliente>.Success(cliente);
        }

        public async Task<IEnumerable<Cliente>> BrowseAsync(string text, int limit,CancellationToken ct)
        {
            return await _dbContext.Cliente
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
        }
       
        public async Task<Result<Cliente>> UpdateAsync(Cliente cliente, CancellationToken ct)
        {
            var row = await _dbContext.Cliente.FindAsync(new object[] { cliente.Id }, ct);

            if (row is null)
                return Result<Cliente>.Failure(Errors.Clientes.NoEncontrado);

            // Solo lo que el PUT puede cambiar. Lo que no está acá, no se toca.
            row.Codigo = cliente.Codigo;
            row.CUIT = cliente.CUIT;
            row.RazonSocial = cliente.RazonSocial;
            row.CategoriaIVAId = cliente.CategoriaIVAId;
            row.FechaNacimiento = cliente.FechaNacimiento;            
            row.Activo = cliente.Activo;
            row.UpdatedUserId = cliente.UpdatedUserId;
            row.UpdatedDateUtc = cliente.UpdatedDateUtc;  // lo setea el UseCase

            await _dbContext.SaveChangesAsync(ct);
            return Result<Cliente>.Success(ToEntity(row));
        }
        private static Cliente ToEntity(Models.Cliente row) => new()
        {
            Id = row.Id,
            Codigo = row.Codigo,
            CUIT = row.CUIT,
            RazonSocial = row.RazonSocial,
            CategoriaIVAId = row.CategoriaIVAId,
            FechaNacimiento = row.FechaNacimiento,
            Activo = row.Activo,
            CreateUserId = row.CreateUserId,
            CreatedDateUtc = row.CreatedDateUtc,
            UpdatedUserId = row.UpdatedUserId ?? 0,
            UpdatedDateUtc = row.UpdatedDateUtc ?? default
        };
    }
}
