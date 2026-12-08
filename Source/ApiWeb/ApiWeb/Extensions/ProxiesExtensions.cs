using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = System.Net.IPNetwork;

namespace ApiWeb.Extensions;

/// <summary>
/// Detrás de un proxy inverso (IIS, nginx, un balanceador) la conexión llega desde el proxy: sin esto todos los clientes
/// comparten su IP, y con ella el límite de logins por IP y la IP de la bitácora. Solo se cree el X-Forwarded-For de un
/// proxy de confianza (loopback, que ya lo es por defecto, y los de <c>Proxies:Confiables</c>): si no, cualquiera
/// mandaría ese header para saltear el límite. Se toma un solo salto: el cliente que vio el proxy de confianza.
/// </summary>
public static class ProxiesExtensions
{
    /// <summary>IPs o redes CIDR de los proxies de confianza (p. ej. <c>10.0.0.5</c> o <c>10.0.0.0/24</c>).</summary>
    public const string SeccionConfiables = "Proxies:Confiables";

    public static IServiceCollection AddProxiesConfiables(this IServiceCollection services, IConfiguration configuration)
    {
        var confiables = Leer(configuration);
        services.Configure<ForwardedHeadersOptions>(opciones =>
        {
            opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            foreach (var red in confiables)
                opciones.KnownIPNetworks.Add(red);
        });
        return services;
    }

    // Se valida al arrancar: un proxy mal escrito dejaría a todos los clientes con la IP del proxy sin que nadie lo note.
    private static List<IPNetwork> Leer(IConfiguration configuration)
    {
        var seccion = configuration.GetSection(SeccionConfiables);
        var valores = seccion.GetChildren().Select(c => c.Value).Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
        // Un valor suelto (Proxies__Confiables=10.0.0.5, sin índice) no es una lista: se ignoraría sin avisar.
        if (valores.Count == 0 && !string.IsNullOrWhiteSpace(seccion.Value))
            throw new InvalidOperationException(
                $"{SeccionConfiables}: '{seccion.Value}' tiene que ser una lista ({SeccionConfiables}:0, {SeccionConfiables}:1...).");

        return [.. valores.Select(v => Red(v!.Trim()))];
    }

    private static IPNetwork Red(string valor)
    {
        var direccion = valor.Split('/')[0];
        // IPAddress acepta formas cortas ("10.1" es 10.0.0.1): una IPv4 se exige completa, con sus cuatro números.
        var completa = direccion.Contains(':') || direccion.Count(c => c == '.') == 3;
        if (completa && IPNetwork.TryParse(valor, out var red))
            return red;
        if (completa && !valor.Contains('/') && IPAddress.TryParse(valor, out var ip))
            return new IPNetwork(ip, ip.GetAddressBytes().Length * 8);
        throw new InvalidOperationException($"{SeccionConfiables}: '{valor}' no es una IP ni una red CIDR.");
    }
}
