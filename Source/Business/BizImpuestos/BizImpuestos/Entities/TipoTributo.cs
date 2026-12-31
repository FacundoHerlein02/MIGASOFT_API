namespace BizImpuestos.Entities;

/// <summary>
/// Clase de tributo de un documento: percepciones, impuestos internos, etc. No incluye el IVA, que tiene su alícuota.
/// Catálogo de sistema: solo se carga por script. No lleva porcentajes: dependen del cliente y de la provincia.
/// </summary>
public class TipoTributo
{
    public int Id { get; init; }

    /// <summary>Código estable: es el que lee el código. La descripción puede cambiar.</summary>
    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Código de tributo de ARCA (WSFEv1, Tributo.Id). Varios tipos propios pueden compartirlo.</summary>
    public short CodigoArca { get; init; }

    /// <summary>El tributo es de una provincia: sin ella no se puede cargar.</summary>
    public bool RequiereProvincia { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
