using BidPulse.Application.DTOs;
using FluentValidation;

namespace BidPulse.Application.Validators;

public sealed class UpdateStatusRequestValidator : AbstractValidator<UpdateStatusRequest>
{
    public UpdateStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("El estado debe ser New, Analyzed, AlertSent o Discarded.");
    }
}

public sealed class ExternalTenderPayloadValidator : AbstractValidator<ExternalTenderPayloadDto>
{
    public ExternalTenderPayloadValidator()
    {
        RuleFor(x => x.ExternalCode)
            .NotEmpty().WithMessage("El código externo (ExternalCode) es obligatorio.")
            .MaximumLength(64).WithMessage("El código externo no puede exceder los 64 caracteres.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título de la oportunidad es obligatorio.")
            .MinimumLength(5).WithMessage("El título debe tener al menos 5 caracteres.")
            .MaximumLength(300);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .MinimumLength(10).WithMessage("La descripción debe tener al menos 10 caracteres.");

        RuleFor(x => x.Organization)
            .NotEmpty().WithMessage("El organismo comprador o empresa es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.EstimatedAmount)
            .GreaterThanOrEqualTo(0).When(x => x.EstimatedAmount.HasValue)
            .WithMessage("El monto estimado no puede ser negativo.");
    }
}
