namespace BizClientes.Domain;

/// <summary>
/// Formatos de contacto: valores de la columna TipoContacto.Formato.
/// Definen cómo se valida y normaliza el valor que carga el usuario (ver <see cref="ReglasContacto"/>).
/// </summary>
public static class FormatoContacto
{
    public const string Email = "EMAIL";
    public const string Telefono = "TELEFONO";
    public const string Web = "WEB";
    public const string Texto = "TEXTO";
}
