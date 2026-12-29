using System.Reflection;
using FluentValidation;
using FluentValidation.Validators;

namespace TestsArquitectura;

/// <summary>
/// Toda lista de objetos de un request rechaza las filas nulas con RuleForEach(...).NotNull(). El JSON las admite aunque
/// el tipo no sea nullable, y SetValidator y ChildRules se las saltean: sin la regla, el pedido termina en un 500.
/// </summary>
public class FilasNulasTests
{
    [Fact]
    public void Toda_lista_de_objetos_de_un_request_rechaza_filas_nulas()
    {
        var descriptores = ValidadoresApiWeb.Descriptores();
        var listas = ValidadoresApiWeb.Requests()
            .SelectMany(r => r.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => (Request: r, Propiedad: p, Fila: TipoDeFila(p.PropertyType))))
            .Where(l => l.Fila is not null)
            .ToList();
        listas.ShouldNotBeEmpty();

        var sinRegla = listas
            .Where(l => !descriptores.Any(d => d.Tipo.IsAssignableFrom(l.Request) && RechazaNulas(d.Descriptor, l.Propiedad.Name, l.Fila!)))
            .Select(l => $"{l.Request.Name}.{l.Propiedad.Name}")
            .ToList();

        sinRegla.ShouldBeEmpty("a estas listas les falta RuleForEach(...).NotNull()");
    }

    // La regla de RuleForEach valida el tipo de la fila; una de RuleFor, el de la lista entera.
    private static bool RechazaNulas(IValidatorDescriptor descriptor, string propiedad, Type fila) =>
        descriptor.GetRulesForMember(propiedad)
            .Any(regla => regla.TypeToValidate == fila && regla.Components.Any(c => c.Validator is INotNullValidator));

    // El tipo de la fila si es una lista de objetos; null si no es una lista o si sus filas no pueden ser nulas (int, byte).
    private static Type? TipoDeFila(Type tipo) =>
        tipo == typeof(string)
            ? null
            : tipo.GetInterfaces().Append(tipo)
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                .Select(i => i.GetGenericArguments()[0])
                .FirstOrDefault(fila => !fila.IsValueType);
}
