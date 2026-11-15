using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class EnvaseStock
    {
        public int Id { get; set; }

        public int SucursalId { get; set; }

        public int EnvaseId { get; set; }

        public int Stock { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }
    }
}
