namespace DCCore.Models
{
    public class ClienteEnvaseSaldoModel
    {
        public int Id { get; set; }
        public int IdCliente {  get; set; }
        public int IdEnvase {  get; set; }
        public int CantidadPrestada { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc {  get; set; }
    }    
}
