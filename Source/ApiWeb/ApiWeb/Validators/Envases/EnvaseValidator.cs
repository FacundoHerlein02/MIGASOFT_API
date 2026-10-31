
using BizEnvases.Entities;
using FluentValidation;
namespace ApiWeb.Validators.Envases
{
    public class EnvaseValidator : AbstractValidator<Envase>
    {
        public EnvaseValidator() 
        {
            RuleFor(dto => dto.Codigo)
                .NotEmpty().WithMessage("El evnase debe tener un código.")
                .MaximumLength(5).WithMessage("El código no puede superar los 5 caracteres.");

            RuleFor(dto => dto.Descripcion)
                .NotEmpty().WithMessage("El envase debe tener una descripción.")
                .MaximumLength(50).WithMessage("La descripción no puede superar los 50 caracteres.");
        }            
    }
}
