using System;
using System.Collections.Generic;
using System.Text;

namespace BizArticulos.Entities
{
    public class UnidadMedida
    {
        public int Id { get; set; }

        public string Descripcion { get; set; } = null!;

        public string Simbolo { get; set; } = null!;

        public bool Activo { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }

        public bool IsDeleted { get; set; }

        public int? DeletedUserId { get; set; }

        public DateTime? DeletedDateUtc { get; set; }
    }
}
