using BizEnvases.QueryResults;
using BizEnvases.Interfaces;
using DCEnvases.DTO;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;
using System.Text;

namespace DCEnvases.Presenters
{
    public class EnvaseKardexMovimientosPresenter : IEnvasesPresenter<EnvaseKardexMovimientosQueryResult,EnvaseKardexMovimientosDTO>
    {
        public IEnumerable<EnvaseKardexMovimientosDTO> Present(IEnumerable<EnvaseKardexMovimientosQueryResult> data)
        {
            return data.Select(x => new EnvaseKardexMovimientosDTO
            {
                Id = x.Id,
                FechaMovimiento = x.FechaMovimiento,
                IdCliente = x.IdCliente,
                RazonSocial = x.RazonSocial,
                CUIT = x.CUIT,
                IdSucursal = x.IdSucursal,
                Sucursal = x.Sucursal,
                IdTipoMovimiento = x.IdTipoMovimiento,
                Movimiento = x.Movimiento,
                IdEnvase = x.IdEnvase,
                CodEnvase = x.CodEnvase,
                Envase = x.Envase,
                Cantidad = x.Cantidad,
                Observaciones = x.Observaciones
            });
        }
    }
}
