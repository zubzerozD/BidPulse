using BidPulse.Application.DTOs;
using FluentValidation;

namespace BidPulse.Application.Validators;

public sealed class UpdateMonitoringRuleRequestValidator : AbstractValidator<UpdateMonitoringRuleRequest>
{
    public UpdateMonitoringRuleRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la regla es obligatorio.")
            .MaximumLength(120);

        RuleFor(x => x.KeywordsCsv)
            .NotEmpty().WithMessage("Debe configurar al menos una palabra clave de monitoreo.");

        RuleFor(x => x.AlertThresholdScore)
            .InclusiveBetween(0, 100).WithMessage("El umbral de alerta debe estar entre 0 y 100.");

        RuleFor(x => x.WebhookUrl)
            .Must(url => string.IsNullOrWhiteSpace(url) || Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("La URL del Webhook debe ser una URI absoluta válida.");
    }
}
