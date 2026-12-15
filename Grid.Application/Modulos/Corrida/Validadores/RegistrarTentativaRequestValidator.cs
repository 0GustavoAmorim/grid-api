using FluentValidation;
using Grid.Application.Modulos.Corrida.DTOs.Requests;

namespace Grid.Application.Modulos.Corrida.Validadores;

/// <summary>Validador da requisição de registro de tentativa de rota.</summary>
public sealed class RegistrarTentativaRequestValidator : AbstractValidator<RegistrarTentativaRequest>
{
    public RegistrarTentativaRequestValidator()
    {
        RuleFor(r => r.Pontos)
            .NotNull()
            .WithMessage("A lista de pontos de telemetria é obrigatória.")
            .Must(pontos => pontos is { Count: >= 2 })
            .WithMessage("A tentativa deve conter ao menos 2 pontos de telemetria.")
            .Must(pontos => pontos is null || pontos.Count <= 20_000)
            .WithMessage("A tentativa pode conter no máximo 20.000 pontos de telemetria.");

        RuleForEach(r => r.Pontos)
            .SetValidator(new PontoTelemetriaRequestValidator());

        RuleFor(r => r.Pontos)
            .Must(TerSequenciaEstritamenteCrescente)
            .When(r => r.Pontos is { Count: >= 2 })
            .WithMessage("Os pontos devem possuir sequência estritamente crescente.");

        RuleFor(r => r.Pontos)
            .Must(TerTimestampsNaoDecrescentes)
            .When(r => r.Pontos is { Count: >= 2 })
            .WithMessage("Os timestamps dos pontos devem estar em ordem cronológica não decrescente.");
    }

    private static bool TerSequenciaEstritamenteCrescente(IReadOnlyList<PontoTelemetriaRequest> pontos)
    {
        for (var i = 1; i < pontos.Count; i++)
        {
            if (pontos[i].Sequencia <= pontos[i - 1].Sequencia)
                return false;
        }

        return true;
    }

    private static bool TerTimestampsNaoDecrescentes(IReadOnlyList<PontoTelemetriaRequest> pontos)
    {
        for (var i = 1; i < pontos.Count; i++)
        {
            if (pontos[i].RegistradoEm < pontos[i - 1].RegistradoEm)
                return false;
        }

        return true;
    }
}
