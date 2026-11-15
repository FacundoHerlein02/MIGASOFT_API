using System;
using System.Collections.Generic;
using System.Text;

namespace BizListaPrecio.Entities
{
    public class ListaPrecioDetalle
    {
        public int Id { get; set; }

        public int ListaPrecioId { get; set; }

        public int ArticuloId { get; set; }

        public decimal Precio { get; set; }

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }

        public bool IsDeleted { get; set; }

        public int? DeletedUserId { get; set; }

        public DateTime? DeletedDateUtc { get; set; }
    }
}
