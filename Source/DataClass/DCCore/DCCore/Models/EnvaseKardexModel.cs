using System.ComponentModel.DataAnnotations.Schema;

namespace DCCore.Models
{
    public class EnvaseKardexModel
    {
        public int Id { get; set; }
        public int? IdCliente { get; set; }
        [ForeignKey(nameof(IdCliente))]
        public ClienteModel Cliente { get; set; }

        public int IdEnvase { get; set; }
        [ForeignKey(nameof(IdEnvase))]
        public EnvaseModel Envase { get; set; }

        public int IdSucursal { get; set; }
        [ForeignKey(nameof(IdSucursal))]
        public SucursalModel Sucursal { get; set; }

        required
        public char IdTipoMovimiento { get; set; }
        [ForeignKey(nameof(IdTipoMovimiento))]
        public EnvaseKardexTipoMovModel TipoMov {  get; set; }

        public DateTime FechaMovimiento { get; set; }
        public int Cantidad { get; set; }
        public string? Observaciones { get; set; }
        public int CreateUserId { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc { get; set; }
    }     
}
