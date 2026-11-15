using System;
using System.Collections.Generic;
using System.Text;

namespace BizFacturacion.Entities
{
    public class Comprobante
    {
        public int Id { get; set; }
        public int TipoMovId { get; set; }
        public int SucursalId { get; set; }
        public DateTime Fecha { get; set; }
        public int Prefijo { get; set; }
        public int Numero { get; set; }
        public int ClienteId { get; set; }
        public string RazonSocial { get; set; } = null!;
        public string Cuit {  get; set; } = null!;
        public int CategoriaIVAId { get; set; }
        public int MonedaId { get; set; }
        public decimal Cotizacion { get; set; }
        public decimal NetoGravado { get; set; }
        public decimal NetoNoGravado { get; set; }
        public decimal NetoExento { get; set; }
        public decimal TotalIVA { get; set; }
        public decimal TotalDescuentos { get; set; }
        public decimal TotalComprobante { get; set; }
    }
}
