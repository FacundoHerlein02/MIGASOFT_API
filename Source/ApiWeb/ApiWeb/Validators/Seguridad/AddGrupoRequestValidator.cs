using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Forma del alta. El código es la clave estable del grupo: mayúsculas, números y guion bajo.</summary>
public class AddGrupoRequestValidator : AbstractValidator<AddGrupoRequest>
{
    public AddGrupoRequestValidator()
    {
        Include(new DatosGrupoRequestValidator());

        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El código del grupo es obligatorio.")
            .Matches(@"^[A-Z0-9_]{2,30}\z")
            .WithMessage("El código del grupo lleva de 2 a 30 mayúsculas, números o guion bajo (p. ej. CAJEROS).");
    }
}
