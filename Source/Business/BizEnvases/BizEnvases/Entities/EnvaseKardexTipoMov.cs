using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseKardexTipoMov
    {
        public char Id { get; set; }
        required
        public string Descripcion { get; set; }
        public char Impacto { get; set; }
    }
}
