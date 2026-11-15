using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Entities
{
    public class ClienteEnvaseSaldo
    {
        public int Id { get; set; }

        public int ClienteId { get; set; }

        public int EnvaseId { get; set; }

        public int CantidadPrestada { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }
    }
}
