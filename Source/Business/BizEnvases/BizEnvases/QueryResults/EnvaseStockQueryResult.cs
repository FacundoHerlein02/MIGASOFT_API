using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.QueryResults
{
    public class EnvaseStockQueryResult
    {
        public int Id { get; set; }
        public int SucursalId { get; set; }
        public string Sucursal { get; set; } = null!;
        public int EnvaseId { get; set; }
        public string Codigo { get; set; } = null!;
        public string Envase { get; set; } = null!;
        public int Stock { get; set; }
    }
}
