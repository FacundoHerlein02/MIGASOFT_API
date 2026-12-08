using System.Reflection;
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace TestsArquitectura;

/// <summary>
/// Todo texto que entra por un request tiene un largo máximo en su validador (MaximumLength, Length o un Matches con
/// cuantificador acotado). El límite del body corta lo grosero; esto evita que un texto largo llegue a la base y
/// termine en un 500 por truncamiento en vez de un 400 con el campo.
/// </summary>
public partial class TopesDeEntradaTests
{
    [Fact]
    public void Todo_texto_de_un_request_tiene_un_largo_maximo()
    {
        var validadores = Validadores();
        var requests = Ensamblados.ApiWeb.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, Namespace: not null }
                        && t.Namespace.StartsWith("ApiWeb.Contracts", StringComparison.Ordinal)
                        && t.Name.EndsWith("Request", StringComparison.Ordinal))
            .ToList();
        requests.ShouldNotBeEmpty();

        var sinTope = requests
            .SelectMany(r => r.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string))
                .Where(p => !validadores.Any(v => v.Tipo.IsAssignableFrom(r) && TieneTope(v.Descriptor, p.Name)))
                .Select(p => $"{r.Name}.{p.Name}"))
            .ToList();

        sinTope.ShouldBeEmpty("estos textos no tienen largo máximo en ningún validador");
    }

    private static bool TieneTope(IValidatorDescriptor descriptor, string propiedad) =>
        descriptor.GetRulesForMember(propiedad)
            .SelectMany(regla => regla.Components)
            .Any(c => c.Validator is ILengthValidator { Max: > 0 }
                      || c.Validator is IRegularExpressionValidator { Expression: var patron } && CuantificadorAcotado().IsMatch(patron));

    // Termina en {n} o {n,m} y $: el largo tiene techo ({1,}$ no lo tiene).
    [GeneratedRegex(@"\{\d+(,\d+)?\}\$$")]
    private static partial Regex CuantificadorAcotado();

    // Instancia cada validador de ApiWeb con sus dependencias (TimeProvider, el validador de los ítems).
    private static List<(Type Tipo, IValidatorDescriptor Descriptor)> Validadores()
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
