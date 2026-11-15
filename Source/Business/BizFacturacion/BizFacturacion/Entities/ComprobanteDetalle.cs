using System;
using System.Collections.Generic;
using System.Text;

namespace BizFacturacion.Entities
{
    public class ComprobanteDetalle
    {
        public int Id { get; set; }
        public int ComprobanteId { get; set; }
        public int ArticuloId { get; set; }
        public string Descripcion { get; set; } = null!;
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal ImporteGravado { get; set; }
        public decimal ImporteNoGravado { get; set; }
        public decimal ImporteExento { get; set; }
        public int AlicuotaIVAId { get; set; }
        public decimal AlicuotaIVAPorcentaje { get; set; }
        public decimal ImporteIVA { get; set; }
        public decimal TotalRenglon {  get; set; }
    }
}
