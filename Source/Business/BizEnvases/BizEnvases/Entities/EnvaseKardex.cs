using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseKardex
    {
        public int Id { get; set; }

        public int? ClienteId { get; set; }

        public int EnvaseId { get; set; }

        public int SucursalId { get; set; }

        public string TipoMovimientoId { get; set; } = null!;

        public DateTime FechaMovimiento { get; set; }

        public int Cantidad { get; set; }

        public string? Observaciones { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }
    }
}
