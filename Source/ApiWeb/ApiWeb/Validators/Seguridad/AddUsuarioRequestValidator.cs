using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Forma del alta: solo las reglas comunes con la modificación.</summary>
public class AddUsuarioRequestValidator : AbstractValidator<AddUsuarioRequest>
{
    public AddUsuarioRequestValidator()
    {
        Include(new DatosUsuarioRequestValidator());
    }
}
