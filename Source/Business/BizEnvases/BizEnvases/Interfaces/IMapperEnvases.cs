using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Interfaces
{
    public interface IMapperEnvases<TEntity, TOutput>
    {
        TEntity ToEntity(TOutput dto);      
        TOutput ToDTO(TEntity entity);
    }
}
