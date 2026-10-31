using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.QueryResults
{
    public class EnvaseKardexMovimientosQueryResult
    {
        public int Id { get; set; }
        public int? IdCliente { get; set; }
        public string RazonSocial { get; set; }
        public string CUIT { get; set; }
        public int IdEnvase { get; set; }
        public string Envase { get; set; }
        public string CodEnvase { get; set; }
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; }
        public char IdTipoMovimiento { get; set; }
        public string Movimiento { get; set; }
        public DateTime FechaMovimiento { get; set; }
        public int Cantidad { get; set; }
        public string? Observaciones { get; set; }
    }
}
