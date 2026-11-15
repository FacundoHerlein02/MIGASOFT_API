using System;
using System.Collections.Generic;
using System.Text;

namespace BizImpuestos.Entities
{
    public class AlicuotaIVA
    {
        public int Id { get; set; }

        public decimal Alicuota { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }

        public bool IsDeleted { get; set; }

        public int? DeletedUserId { get; set; }

        public DateTime? DeletedDateUtc { get; set; }
    }
}
