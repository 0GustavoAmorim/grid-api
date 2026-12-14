using FluentValidation;
using Grid.Application.Modulos.Corrida.DTOs.Requests;

namespace Grid.Application.Modulos.Corrida.Validadores;

/// <summary>Validador de cada ponto de telemetria GPS enviado na requisição.</summary>
public sealed class PontoTelemetriaRequestValidator : AbstractValidator<PontoTelemetriaRequest>
{
    public PontoTelemetriaRequestValidator()
    {
        RuleFor(p => p.Sequencia)
            .GreaterThanOrEqualTo(0)
            .WithMessage("A sequência do ponto deve ser maior ou igual a zero.");

        RuleFor(p => p.Longitude)
            .InclusiveBetween(-180.0, 180.0)
            .WithMessage("A longitude deve estar entre -180 e 180 graus.");

        RuleFor(p => p.Latitude)
            .InclusiveBetween(-90.0, 90.0)
            .WithMessage("A latitude deve estar entre -90 e 90 graus.");

        RuleFor(p => p.VelocidadeKmh)
            .GreaterThanOrEqualTo(0.0)
            .WithMessage("A velocidade não pode ser negativa.");

        RuleFor(p => p.DirecaoGraus)
            .InclusiveBetween(0.0, 360.0)
            .WithMessage("A direção deve estar entre 0 e 360 graus.");

        RuleFor(p => p.PrecisaoHorizontalMetros)
            .GreaterThanOrEqualTo(0.0)
            .When(p => p.PrecisaoHorizontalMetros.HasValue)
            .WithMessage("A precisão horizontal não pode ser negativa.");

        RuleFor(p => p.RegistradoEm)
            .NotEqual(default(DateTimeOffset))
            .WithMessage("O instante de registro do ponto é obrigatório.");
    }
}
