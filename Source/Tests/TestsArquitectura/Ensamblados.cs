using System.Reflection;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Assembly = System.Reflection.Assembly;

namespace TestsArquitectura;

/// <summary>
/// Ensamblados de la solución, descubiertos en la carpeta de salida de los tests. Un módulo nuevo entra solo
/// en las reglas cuando se agrega como ProjectReference de TestsArquitectura.csproj.
/// </summary>
internal static class Ensamblados
{
    public static IReadOnlyList<Assembly> Business { get; } = Cargar("Biz*.dll");

    public static IReadOnlyList<Assembly> DataClass { get; } = Cargar("DC*.dll");

    public static Assembly ApiWeb { get; } = typeof(Program).Assembly;

    /// <summary>Modelo de tipos de toda la solución para las reglas de ArchUnitNET. Se carga una sola vez.</summary>
    public static Architecture Arquitectura { get; } =
        new ArchLoader().LoadAssemblies([.. Business, .. DataClass, ApiWeb]).Build();

    public static Assembly PorNombre(string nombre) =>
        Business.Concat(DataClass).Append(ApiWeb).Single(a => a.GetName().Name == nombre);

    /// <summary>
    /// Ensamblados que usa de verdad: el compilador solo deja la referencia si el código usa algún tipo de ese ensamblado.
    /// </summary>
    public static IReadOnlyList<string> Referencias(Assembly ensamblado) =>
        [.. ensamblado.GetReferencedAssemblies().Select(r => r.Name!)];

    private static Assembly[] Cargar(string patron) =>
        [.. Directory.GetFiles(AppContext.BaseDirectory, patron)
            .Select(ruta => Assembly.Load(AssemblyName.GetAssemblyName(ruta)))
            .OrderBy(a => a.GetName().Name)];
}
