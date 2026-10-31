using System;
using System.Collections.Generic;
using System.Text;

namespace BizArticulos.Entities
{
    public class Articulo
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public int ArticuloTipoId { get; set; }
        public int ArticuloMedidaId { get; set; }
        public bool ControlaStock { get; set; }
        public int AlicuotaIVAId { get; set; }
        public decimal PrecioCostoActual { get; set; }
        public bool Activo { get; set; } 
    }
}
