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
                ClienteId = x.ClienteId,
                RazonSocial = x.RazonSocial,
                CUIT = x.CUIT,
                SucursalId = x.SucursalId,
                Sucursal = x.Sucursal,
                TipoMovimientoId = x.TipoMovimientoId,
                Movimiento = x.Movimiento,
                EnvaseId = x.EnvaseId,
                CodEnvase = x.CodEnvase,
                Envase = x.Envase,
                Cantidad = x.Cantidad,
                Observaciones = x.Observaciones
            });
        }
    }
}
