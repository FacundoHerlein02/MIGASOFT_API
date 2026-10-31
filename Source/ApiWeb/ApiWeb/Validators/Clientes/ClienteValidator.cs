using BizClientes.Entities;
using FluentValidation;

namespace ApiWeb.Validators.Clientes
{
    public class ClienteValidator : AbstractValidator<Cliente>
    {
       public ClienteValidator(TimeProvider timeProvider) 
       {
            RuleFor(dto => dto.CUIT)
                .NotEmpty().WithMessage("El CUIT es obligatorio.")
                .Must(c => c.Replace("-", "").Trim().All(char.IsAsciiDigit))
                    .WithMessage("El CUIT debe ser numérico.")
                .Must(c => c.Replace("-", "").Trim().Length <= 11)
                    .WithMessage("El DNI/CUIT no debe superar los 11 dígitos.");

            RuleFor(dto => dto.RazonSocial)
                .NotEmpty().WithMessage("La razón social es obligatoria.");

            RuleFor(dto => dto.IdCategoriaIVA)
                .GreaterThan(0).WithMessage("El IdCategoriaIVA es obligatorio");

            RuleFor(dto => dto.FechaNacimiento)
                .NotEmpty().WithMessage("La fecha de nacimiento es obligatoria.")
                .LessThanOrEqualTo(_ => timeProvider.GetLocalNow().DateTime).WithMessage("La fecha de nacimiento no puede ser futura.")
                .GreaterThan(new DateTime(1900, 1, 1)).WithMessage("La fecha de nacimiento no es válida.");

            RuleFor(dto => dto.Mail)
                .NotEmpty().WithMessage("El mail es obligatorio.")
                .MaximumLength(254).WithMessage("El mail no puede superar los 254 caracteres.")
                .EmailAddress().WithMessage("El mail no tiene un formato válido.");

            RuleFor(dto => dto.Telefono)
                .NotEmpty().WithMessage("El teléfono es obligatorio.");
       }
    }
}
