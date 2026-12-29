using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace TestsArquitectura;

/// <summary>Los requests de ApiWeb y las reglas de sus validadores, para los tests que exigen una regla en todos.</summary>
internal static class ValidadoresApiWeb
{
    public static IReadOnlyList<Type> Requests() =>
        [.. Ensamblados.ApiWeb.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, Namespace: not null }
                        && t.Namespace.StartsWith("ApiWeb.Contracts", StringComparison.Ordinal)
                        && t.Name.EndsWith("Request", StringComparison.Ordinal))];

    /// <summary>Instancia cada validador de ApiWeb con sus dependencias (TimeProvider, el validador de los ítems).</summary>
    public static IReadOnlyList<(Type Tipo, IValidatorDescriptor Descriptor)> Descriptores()
    {
        var tipos = Ensamblados.ApiWeb.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Select(t => (Validador: t, Tipo: TipoValidado(t)))
            .Where(v => v.Tipo is not null)
            .ToList();

        var servicios = new ServiceCollection().AddSingleton(TimeProvider.System);
        foreach (var (validador, tipo) in tipos)
            servicios.AddTransient(typeof(IValidator<>).MakeGenericType(tipo!), validador);
        using var proveedor = servicios.BuildServiceProvider();

        return [.. tipos.Select(v => (v.Tipo!,
            ((IValidator)ActivatorUtilities.CreateInstance(proveedor, v.Validador)).CreateDescriptor()))];
    }

    private static Type? TipoValidado(Type tipo)
    {
        for (var actual = tipo.BaseType; actual is not null; actual = actual.BaseType)
            if (actual.IsGenericType && actual.GetGenericTypeDefinition() == typeof(AbstractValidator<>))
                return actual.GetGenericArguments()[0];
        return null;
    }
}
