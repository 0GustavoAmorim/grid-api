using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de simulação de classe competitiva.</summary>
public sealed class SimularClasseCarroRequestValidator : AbstractValidator<SimularClasseCarroRequest>
{
    public SimularClasseCarroRequestValidator()
    {
        RuleFor(x => x.PotenciaCv)
            .InclusiveBetween(20, 3000)
            .WithMessage("A potência deve estar entre 20 e 3000 cv.");

        RuleFor(x => x.PesoKg)
            .InclusiveBetween(300m, 5000m)
            .WithMessage("O peso deve estar entre 300 e 5000 kg.");
    }
}
