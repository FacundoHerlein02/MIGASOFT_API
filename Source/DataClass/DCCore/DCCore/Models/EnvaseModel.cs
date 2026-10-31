namespace DCCore.Models
{
    public class EnvaseModel
    {
        public int Id { get; set; }

        required
        public string Codigo { get; set; } 

        required
        public string Descripcion { get; set; }
        public int CreateUserId { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public int UpdatedUserId { get; set; }
        public DateTime UpdatedDateUtc { get; set; }
    }
}