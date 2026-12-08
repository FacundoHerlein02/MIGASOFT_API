namespace BizSeguridad.Domain;

/// <summary>
/// Detalle de la bitácora para lo que se hace con un comando de consola: el autor es SISTEMA, y acá queda quién lo
/// corrió y en qué máquina.
/// </summary>
public static class OrigenConsola
{
    public static string Describir(string usuarioWindows, string maquina)
    {
        var texto = $"Consola del servidor: {usuarioWindows} en {maquina}.";
        return texto.Length <= ReglasPermisos.LargoMaximoDetalle
            ? texto
            : texto[..(ReglasPermisos.LargoMaximoDetalle - 3)] + "...";
    }
}
