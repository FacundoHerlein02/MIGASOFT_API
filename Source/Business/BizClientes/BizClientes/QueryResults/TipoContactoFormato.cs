namespace BizClientes.QueryResults;

/// <summary>Lo mínimo de un tipo de contacto para validar: la descripción va en el mensaje de error.</summary>
public sealed record TipoContactoFormato(int Id, string Descripcion, string Formato);
