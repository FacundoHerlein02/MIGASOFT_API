using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseKardexTipoMov
    {
        public string Id { get; set; } = null!;

        public string Descripcion { get; set; } = null!;

        public string Impacto { get; set; } = null!;

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }

        public bool IsDeleted { get; set; }

        public int? DeletedUserId { get; set; }

        public DateTime? DeletedDateUtc { get; set; }
    }
}
