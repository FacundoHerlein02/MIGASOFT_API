using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.QueryResults
{
    public class EnvaseStockQueryResult
    {
        public int Id { get; set; }
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; }
        public int IdEnvase { get; set; }
        public string Codigo { get; set; }
        public string Envase { get; set; }
        public int Stock { get; set; }
    }
}
