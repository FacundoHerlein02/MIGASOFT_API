using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Solo forma y tope: si el token es válido lo decide AddRenovacionSesionUseCase.</summary>
public class AddRenovacionSesionRequestValidator : AbstractValidator<AddRenovacionSesionRequest>
{
    // El token que emite la API tiene 43 caracteres (32 bytes en base64url): el tope deja margen sin aceptar textos enormes.
    private const int LargoMaximoRefreshToken = 100;

    public AddRenovacionSesionRequestValidator()
    {
        RuleFor(r => r.RefreshToken)
            .NotEmpty().WithMessage("El refresh token es obligatorio.")
            .MaximumLength(LargoMaximoRefreshToken).WithMessage($"El refresh token no debe superar los {LargoMaximoRefreshToken} caracteres.");
    }
}
