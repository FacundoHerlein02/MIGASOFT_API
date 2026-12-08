using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace TestsArquitectura;

/// <summary>
/// Estándar REST de los endpoints (AGENTS.md §5, "Controladores"): rutas en minúscula y kebab-case, sin verbos
/// (el verbo es el método HTTP), ids con :int, un Name único por acción y un summary para Swagger.
/// </summary>
public partial class EstandarEndpointsTests
{
    private const string Prefijo = "MIGASOFT";

    // Verbos que no van en la URL: lo que se hace lo dice GET, POST, PUT o DELETE.
    private static readonly string[] VerbosProhibidos = ["get", "add", "update", "delete", "browse", "create", "post", "put"];

    private sealed record Endpoint(MethodInfo Accion, string Metodo, string Ruta, string? Nombre)
    {
        public override string ToString() => $"{Metodo} {Ruta} ({Accion.DeclaringType!.Name}.{Accion.Name})";
    }

    private static readonly Endpoint[] Endpoints = [.. Ensamblados.ApiWeb.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>().Select(h => new Endpoint(
            m, h.HttpMethods.Single(), RutaCompleta(m.DeclaringType!, h.Template), h.Name)))];

    // Una ruta que empieza con "/" es absoluta (recurso anidado): no lleva el prefijo del controller.
    private static string RutaCompleta(Type controller, string? plantilla)
    {
        if (plantilla?.StartsWith('/') == true)
            return plantilla.TrimStart('/');

        var baseRuta = controller.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;
        return string.IsNullOrEmpty(plantilla) ? baseRuta : $"{baseRuta}/{plantilla}";
    }

    [Fact]
    public void Hay_endpoints_para_revisar() => Endpoints.Length.ShouldBeGreaterThan(0);

    [Fact]
    public void Toda_ruta_empieza_con_el_prefijo_y_usa_minusculas_en_kebab_case_sin_verbos()
    {
        var invalidas = Endpoints.Where(e =>
        {
            var segmentos = e.Ruta.Split('/');
            return segmentos[0] != Prefijo || segmentos.Skip(1).Any(s => !SegmentoValido(s));
        });

        invalidas.ShouldBeEmpty("las rutas siguen el estándar REST: MIGASOFT/recurso-en-plural/{id:int}/sub-recurso");
    }

    [Fact]
    public void Todo_parametro_id_de_la_ruta_es_numerico()
    {
        var sinRestriccion = Endpoints.Where(e => Parametros().Matches(e.Ruta)
            .Any(p => (p.Groups["nombre"].Value == "id" || p.Groups["nombre"].Value.EndsWith("Id", StringComparison.Ordinal))
                && p.Groups["restriccion"].Value != "int"));

        sinRestriccion.ShouldBeEmpty("un {id} sin :int deja pasar texto y la API responde 400 en vez de 404");
    }

    [Fact]
    public void Toda_accion_tiene_un_nombre_unico_sin_sufijo_Async()
    {
        Endpoints.Where(e => string.IsNullOrWhiteSpace(e.Nombre) || e.Nombre.EndsWith("Async", StringComparison.Ordinal))
            .ShouldBeEmpty("el Name es el operationId de Swagger: <Verbo><Recurso>, p. ej. GetEnvase");

        Endpoints.GroupBy(e => e.Nombre).Where(g => g.Count() > 1).Select(g => g.Key)
            .ShouldBeEmpty("dos acciones con el mismo Name rompen CreatedAtRoute y Swagger");
    }

    [Fact]
    public void Toda_accion_tiene_summary_para_Swagger()
    {
        var xml = Path.Combine(AppContext.BaseDirectory, $"{Ensamblados.ApiWeb.GetName().Name}.xml");
        File.Exists(xml).ShouldBeTrue($"falta {xml}: GenerateDocumentationFile tiene que estar activo");

        var documentadas = XDocument.Load(xml).Descendants("member")
            .Where(m => !string.IsNullOrWhiteSpace(m.Element("summary")?.Value))
            .Select(m => m.Attribute("name")!.Value)
            .ToList();

        // Un método sin parámetros figura en el XML sin paréntesis (M:Tipo.Metodo); con parámetros, M:Tipo.Metodo(...).
        Endpoints.Where(e => !documentadas.Any(d =>
                d == $"M:{e.Accion.DeclaringType!.FullName}.{e.Accion.Name}"
                || d.StartsWith($"M:{e.Accion.DeclaringType!.FullName}.{e.Accion.Name}(", StringComparison.Ordinal)))
            .ShouldBeEmpty("cada endpoint lleva un /// <summary> en español: es lo que muestra Swagger");
    }

    private static bool SegmentoValido(string segmento) =>
        Parametros().IsMatch(segmento)
        || (KebabCase().IsMatch(segmento) && !VerbosProhibidos.Any(v => segmento.StartsWith(v, StringComparison.Ordinal)));

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KebabCase();

    [GeneratedRegex(@"\{(?<nombre>[A-Za-z]+)(:(?<restriccion>[a-z]+))?\}")]
    private static partial Regex Parametros();
}
