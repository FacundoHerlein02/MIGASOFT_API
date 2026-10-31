using System.ComponentModel.DataAnnotations.Schema;

namespace DCCore.Models
{
    public class EnvaseStockModel
    {
        public int Id { get; set; }
        public int IdSucursal { get; set; }
        [ForeignKey(nameof(IdSucursal))]
        public SucursalModel Sucursal { get; set; }
        public int IdEnvase { get; set; }
        [ForeignKey(nameof(IdEnvase))]
        public EnvaseModel Envase { get; set; }

        public int Stock { get; set; }
        public int CreateUserId { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc { get; set; }
    }
}
