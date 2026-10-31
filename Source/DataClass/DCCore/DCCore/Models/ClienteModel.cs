using System;
using System.Collections.Generic;
using System.Text;

namespace DCCore.Models
{
    public class ClienteModel
    {
        public int Id { get; set; }
        public string CUIT { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public int IdDireccion { get; set; }
        public int IdCategoriaIVA { get; set; }
        //public int idCC { get; set; }
        public DateTime FechaNacimiento { get; set; }
        public string Mail { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public int CreateUserId { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc { get; set; }
    }    
}
