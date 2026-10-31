using BizEnvases.Entities;
using BizEnvases.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace DCEnvases.Mappers
{
    public class EnvaseKardexMapper : IMapperEnvases<EnvaseKardex, EnvaseKardex>
    {       
        public EnvaseKardex ToEntity(EnvaseKardex dto)
        {
            var movKardex = new EnvaseKardex()
            {
               Id=dto.Id,
               IdCliente=dto.IdCliente,
               IdEnvase=dto.IdEnvase,
               IdSucursal=dto.IdSucursal,
               IdTipoMovimiento=dto.IdTipoMovimiento,
               FechaMovimiento=dto.FechaMovimiento,
               Cantidad=dto.Cantidad,
               Observaciones=dto.Observaciones,
            };

            return movKardex;
        }   
        
        public EnvaseKardex ToDTO(EnvaseKardex entity)
        {
            var movKardex = new EnvaseKardex()
            {
                Id = entity.Id,
                IdCliente = entity.IdCliente,
                IdEnvase = entity.IdEnvase,
                IdSucursal = entity.IdSucursal,
                IdTipoMovimiento = entity.IdTipoMovimiento,
                FechaMovimiento = entity.FechaMovimiento,
                Cantidad = entity.Cantidad,
                Observaciones = entity.Observaciones,
            };

            return movKardex;
        }
    }
}
