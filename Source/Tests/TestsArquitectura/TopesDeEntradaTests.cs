using System.Reflection;
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Validators;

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
        var validadores = ValidadoresApiWeb.Descriptores();
        var requests = ValidadoresApiWeb.Requests();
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
}
