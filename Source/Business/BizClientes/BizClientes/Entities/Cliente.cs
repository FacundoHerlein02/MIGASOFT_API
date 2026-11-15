using System;
using System.Collections.Generic;
using System.Text;

namespace BizClientes.Entities
{
    public class Cliente
    {
        public int Id { get; set; }

        public string Codigo { get; set; } = null!;

        public string CUIT { get; set; } = null!;

        public string RazonSocial { get; set; } = null!;

        public string? NombreFantasia { get; set; }

        public int CategoriaIVAId { get; set; }

        public DateOnly? FechaNacimiento { get; set; }

        public string? Observaciones { get; set; }

        public bool Activo { get; set; } = true;

        public int CreateUserId { get; set; }

        public DateTime CreatedDateUtc { get; set; }

        public int? UpdatedUserId { get; set; }

        public DateTime? UpdatedDateUtc { get; set; }

        public bool IsDeleted { get; set; }

        public int? DeletedUserId { get; set; }

        public DateTime? DeletedDateUtc { get; set; }
    }
}
