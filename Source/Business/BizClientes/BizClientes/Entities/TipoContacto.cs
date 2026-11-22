namespace BizClientes.Entities;

public class TipoContacto
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    /// <summary>Cómo se valida y normaliza el valor del contacto. Ver <c>Domain/FormatoContacto</c>.</summary>
    public string Formato { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }
}
