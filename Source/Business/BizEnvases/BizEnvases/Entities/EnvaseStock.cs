using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseStock
    {
        public int Id { get; set; }
        public int IdSucursal { get; set; }
        public int IdEnvase { get; set; }
        public int Stock { get; set; }
    }
}
