using BizCore.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace DCCore.Repository
{
    public class GenericSearch<TModel, TEntity> : IGenericSearch<TModel, TEntity>
        where TModel : class
        where TEntity : class
    {        
        private readonly DbSet<TModel> _dbSet;
        private readonly IMapper<TModel,TEntity> _mapper;

        public GenericSearch(AppDbContext dbContext, IMapper<TModel,TEntity> mapper)
        {            
            _dbSet= dbContext.Set<TModel>();
            _mapper = mapper;
        }

        public async Task<IEnumerable<TEntity>> GetAsync(Expression<Func<TModel, bool>> predicate, CancellationToken ct)
        {
            var models= await _dbSet.Where(predicate).ToListAsync(ct);

            return models.Select(_mapper.Map).ToList();
        }
    }
}
