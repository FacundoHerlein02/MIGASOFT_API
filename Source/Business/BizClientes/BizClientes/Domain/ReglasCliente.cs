using BizClientes.Entities;
using BizClientes.QueryResults;
using BizCore.Results;
using BizImpuestos.Domain;

namespace BizClientes.Domain;

/// <summary>Reglas puras de la ficha del cliente: direcciones, contactos y sus principales.</summary>
public static class ReglasCliente
{
    private const string CampoTipoContacto = "el tipo de contacto";

    /// <summary>
    /// Valida direcciones y contactos y, si todo es válido, los prepara para guardar:
    /// marca la dirección principal y el contacto principal de cada tipo si faltan, y completa el ValorNormalizado de cada contacto.
    /// Primero valida todo; solo modifica si no hubo errores.
    /// </summary>
    /// <param name="direcciones">Direcciones finales del cliente. Una sola puede ser principal; si no hay ninguna, se marca la primera.</param>
    /// <param name="contactos">Contactos finales del cliente. Se les completa el ValorNormalizado.</param>
    /// <param name="tiposContacto">Tipos de contacto existentes, por Id. Un tipo ausente se informa como inexistente.</param>
    public static Result PrepararDetalle(
        IReadOnlyList<ClienteDireccion> direcciones,
        IReadOnlyList<ClienteContacto> contactos,
        IReadOnlyDictionary<int, TipoContactoFormato> tiposContacto)
    {
        if (direcciones.Count == 0)
            return Result.Failure(Errors.Clientes.DireccionRequerida);

        var notificacion = new Notificacion();

        // Direcciones: una sola principal en todo el cliente. Contactos: una principal por tipo.
        if (direcciones.Count(d => d.EsPrincipal) > 1)
            notificacion.Agregar(Errors.Clientes.DireccionPrincipalDuplicada);

        foreach (var error in PrincipalesDuplicadas(contactos, c => c.TipoContactoId, c => c.EsPrincipal,
                     Errors.Clientes.ContactoPrincipalDuplicado))
            notificacion.Agregar(error);

        var normalizados = NormalizarContactos(contactos, tiposContacto, notificacion);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure();

        // Si no marcaron ninguna, la primera pasa a ser la principal.
        if (!direcciones.Any(d => d.EsPrincipal))
            direcciones[0].EsPrincipal = true;
        MarcarPrincipalesFaltantes(contactos, c => c.TipoContactoId, c => c.EsPrincipal, c => c.EsPrincipal = true);

        foreach (var (contacto, valorNormalizado) in normalizados)
            contacto.ValorNormalizado = valorNormalizado;

        return Result.Success();
    }

    // Calcula el valor normalizado de cada contacto sin modificarlo todavía; los inválidos van a la notificación.
    private static List<(ClienteContacto Contacto, string ValorNormalizado)> NormalizarContactos(
        IReadOnlyList<ClienteContacto> contactos,
        IReadOnlyDictionary<int, TipoContactoFormato> tiposContacto,
        Notificacion notificacion)
    {
        var normalizados = new List<(ClienteContacto, string)>();

        foreach (var tipoId in contactos.Select(c => c.TipoContactoId).Distinct().Where(id => !tiposContacto.ContainsKey(id)))
            notificacion.Agregar(Errors.Clientes.ReferenciaInexistente(CampoTipoContacto, tipoId));

        foreach (var contacto in contactos)
        {
            if (!tiposContacto.TryGetValue(contacto.TipoContactoId, out var tipo))
                continue;

            var valorNormalizado = ReglasContacto.Normalizar(contacto.Valor, tipo.Formato);

            if (valorNormalizado is null)
                notificacion.Agregar(Errors.Clientes.ContactoInvalido(contacto.Valor, tipo.Descripcion));
            else
                normalizados.Add((contacto, valorNormalizado));
        }

        return normalizados;
    }

    private static IEnumerable<AppError> PrincipalesDuplicadas<T>(
        IEnumerable<T> items, Func<T, int> tipo, Func<T, bool> esPrincipal, Func<int, AppError> error) =>
        items.GroupBy(tipo)
             .Where(grupo => grupo.Count(esPrincipal) > 1)
             .Select(grupo => error(grupo.Key));

    // Si un tipo no tiene ninguna principal, la primera de ese tipo pasa a serlo.
    private static void MarcarPrincipalesFaltantes<T>(
        IEnumerable<T> items, Func<T, int> tipo, Func<T, bool> esPrincipal, Action<T> marcar)
    {
        foreach (var grupo in items.GroupBy(tipo))
            if (!grupo.Any(esPrincipal))
                marcar(grupo.First());
    }

    /// <summary>
    /// El cliente marcado como consumidor final es uno solo, de esa categoría de IVA y sin cuenta corriente.
    /// codigoCategoria null = la categoría no existe, que se informa aparte.
    /// </summary>
    public static Result ValidarConsumidorFinal(string? codigoCategoria, bool conCuenta, bool hayOtro)
    {
        var notificacion = new Notificacion();

        if (hayOtro)
            notificacion.Agregar(Errors.Clientes.ConsumidorFinalEnUso);

        if (codigoCategoria is not (null or CodigosCategoriaIVA.ConsumidorFinal))
            notificacion.Agregar(Errors.Clientes.ConsumidorFinalCategoria);

        if (conCuenta)
            notificacion.Agregar(Errors.Clientes.ConsumidorFinalConCuenta);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>
    /// Cada Id que mandó la UI tiene que ser una fila actual de este cliente y no puede repetirse.
    /// Id 0 = fila nueva: no se chequea.
    /// </summary>
    public static Result ValidarPertenencia(
        ClienteDetalle actual,
        IEnumerable<int> direccionIds,
        IEnumerable<int> contactoIds,
        IEnumerable<int> cuentaCorrienteIds)
    {
        var notificacion = new Notificacion();

        AgregarFilasInvalidas(notificacion, "dirección", direccionIds, actual.Direcciones.Select(d => d.Id));
        AgregarFilasInvalidas(notificacion, "contacto", contactoIds, actual.Contactos.Select(c => c.Id));
        AgregarFilasInvalidas(notificacion, "cuenta corriente", cuentaCorrienteIds, actual.CuentasCorrientes.Select(cc => cc.Id));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    private static void AgregarFilasInvalidas(
        Notificacion notificacion, string fila, IEnumerable<int> pedidos, IEnumerable<int> existentes)
    {
        var validos = existentes.ToHashSet();

        foreach (var grupo in pedidos.Where(id => id > 0).GroupBy(id => id))
            if (grupo.Count() > 1 || !validos.Contains(grupo.Key))
                notificacion.Agregar(Errors.Clientes.FilaInvalida(fila, grupo.Key));
    }
}
