using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace BizCore.Interfaces
{
    public interface IGenericSearch<TModel,TEntity>
    {
        //Recibe una funcion que filtra
        //El Expression transforma el codigo en SQL. Esto mejora el rendimiento
        Task<IEnumerable<TEntity>> GetAsync(Expression<Func<TModel, bool>> predicate, CancellationToken ct);
    }
}
