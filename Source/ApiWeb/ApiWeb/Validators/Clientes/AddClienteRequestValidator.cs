using ApiWeb.Contracts.Clientes;
using BizCore.Validations;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

public class AddClienteRequestValidator : AbstractValidator<AddClienteRequest>
{
    public AddClienteRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .MaximumLength(10).WithMessage("El código no debe superar los 10 caracteres.");

        RuleFor(r => r.CUIT)
            .NotEmpty().WithMessage("El CUIT es obligatorio.")
            .MaximumLength(13).WithMessage("El CUIT no tiene un formato válido.")
            .Must(Cuit.EsValido).WithMessage("El CUIT no es válido: verificá los 11 dígitos.");

        RuleFor(r => r.RazonSocial)
            .NotEmpty().WithMessage("La razón social es obligatoria.")
            .MaximumLength(150).WithMessage("La razón social no debe superar los 150 caracteres.");

        RuleFor(r => r.NombreFantasia)
            .MaximumLength(150).WithMessage("El nombre de fantasía no debe superar los 150 caracteres.");

        RuleFor(r => r.Observaciones)
            .MaximumLength(500).WithMessage("Las observaciones no deben superar los 500 caracteres.");

        RuleFor(r => r.CategoriaIVAId)
            .GreaterThan(0).WithMessage("La categoría de IVA es obligatoria.");

        RuleFor(r => r.FechaNacimiento)
            .NotEmpty().WithMessage("La fecha de nacimiento es obligatoria.")
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime))
            .WithMessage("La fecha de nacimiento no puede ser futura.")
            .GreaterThanOrEqualTo(new DateOnly(1900, 1, 1))
            .WithMessage("La fecha de nacimiento no es válida.");

        RuleFor(r => r.Direcciones)
            .NotEmpty().WithMessage("El cliente debe tener al menos una dirección.");

        RuleForEach(r => r.Direcciones).SetValidator(new DireccionRequestValidator());
        RuleForEach(r => r.Contactos).SetValidator(new ContactoRequestValidator());

        When(r => r.CuentaCorriente is not null, () =>
            RuleFor(r => r.CuentaCorriente!).SetValidator(new CuentaCorrienteRequestValidator()));
    }
}
