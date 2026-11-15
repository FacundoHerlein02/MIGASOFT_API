using BizCore.Interfaces;
using BizCore.Results;
using Microsoft.EntityFrameworkCore;
using DCCore.Persistence.Generated;
using System;
using System.Collections.Generic;
using System.Text;

namespace DCCore.Repository
{
    public class GenericRepository<TEntity, TModel> : IGenericRepository<TEntity>
     where TEntity : class
     where TModel : class
    {
        private readonly AppDbContext _dbContext;
        private readonly DbSet<TModel> _dbSet;
        private readonly IMapper<TEntity, TModel> _toModel;
        private readonly IMapper<TModel, TEntity> _toEntity;

        public GenericRepository(
            AppDbContext dbContext,
            IMapper<TEntity, TModel> toModel,
            IMapper<TModel, TEntity> toEntity)
        {
            _dbContext = dbContext;
            _dbSet = dbContext.Set<TModel>();
            _toModel = toModel;
            _toEntity = toEntity;
        }        

        public async Task<Result<TEntity>> AddAsync(TEntity entity, CancellationToken ct)
        {
            var model = _toModel.Map(entity);
            await _dbSet.AddAsync(model, ct);
            await _dbContext.SaveChangesAsync(ct);
            return Result<TEntity>.Success(_toEntity.Map(model));
        }

        public async Task<Result<TEntity>> UpdateAsync(TEntity entity, CancellationToken ct)
        {
            var model = _toModel.Map(entity);

            var keyValues = _dbContext.Model.FindEntityType(typeof(TModel))!
                .FindPrimaryKey()!.Properties
                .Select(p => p.PropertyInfo!.GetValue(model))
                .ToArray();

            var tracked = await _dbSet.FindAsync(keyValues!, ct);

            if (tracked is null)
                return Result<TEntity>.Failure(
                    Errors.Generales.NoEncontrado(typeof(TEntity).Name, string.Join(", ", keyValues!)));

            _dbContext.Entry(tracked).CurrentValues.SetValues(model);
            await _dbContext.SaveChangesAsync(ct);
            return Result<TEntity>.Success(_toEntity.Map(tracked));
        }        
    }
}
