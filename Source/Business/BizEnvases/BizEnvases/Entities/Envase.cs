using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class Envase
    {
        public int Id { get; set; }
        required
        public string Codigo { get; set; }
        required
        public string Descripcion { get; set; }     
    }
}
