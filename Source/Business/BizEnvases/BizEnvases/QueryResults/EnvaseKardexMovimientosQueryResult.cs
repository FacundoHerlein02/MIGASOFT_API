using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.QueryResults
{
    public class EnvaseKardexMovimientosQueryResult
    {
        public int Id { get; set; }
        public int? ClienteId { get; set; }
        public string? RazonSocial { get; set; }
        public string? CUIT { get; set; }
        public int EnvaseId { get; set; }
        public string Envase { get; set; } = null!;
        public string CodEnvase { get; set; } = null!;
        public int SucursalId { get; set; }
        public string Sucursal { get; set; } = null!;
        public string TipoMovimientoId { get; set; } = null!;
        public string Movimiento { get; set; } = null!;
        public DateTime FechaMovimiento { get; set; }
        public int Cantidad { get; set; }
        public string? Observaciones { get; set; }
    }
}
