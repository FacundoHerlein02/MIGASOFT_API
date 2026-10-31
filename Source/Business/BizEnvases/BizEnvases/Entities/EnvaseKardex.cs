using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseKardex
    {
        public int Id { get; set; }
        public int? IdCliente { get; set; }
        public int IdEnvase { get; set; }
        public int IdSucursal { get; set; }
        required
        public char IdTipoMovimiento { get; set; }
        public DateTime FechaMovimiento { get; set; }
        public int Cantidad { get; set; }
        public string? Observaciones { get; set; }
        public int CreateUserId { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc { get; set; }
    }
}
