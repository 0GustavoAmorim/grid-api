using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de atualização de carro na garagem.</summary>
public sealed class AtualizarCarroRequestValidator : AbstractValidator<AtualizarCarroRequest>
{
    public AtualizarCarroRequestValidator()
    {
        RuleFor(x => x.Marca)
            .NotEmpty()
            .WithMessage("A marca do carro é obrigatória.")
            .MaximumLength(60)
            .WithMessage("A marca deve ter no máximo 60 caracteres.");

        RuleFor(x => x.Modelo)
            .NotEmpty()
            .WithMessage("O modelo do carro é obrigatório.")
            .MaximumLength(80)
            .WithMessage("O modelo deve ter no máximo 80 caracteres.");

        RuleFor(x => x.Ano)
            .InclusiveBetween(1950, DateTimeOffset.UtcNow.Year + 1)
            .WithMessage($"O ano deve estar entre 1950 e {DateTimeOffset.UtcNow.Year + 1}.");

        RuleFor(x => x.Tracao)
            .IsInEnum()
            .WithMessage("O tipo de tração informado é inválido.");

        RuleFor(x => x.PotenciaCv)
            .InclusiveBetween(20, 3000)
            .WithMessage("A potência deve estar entre 20 e 3000 cv.");

        RuleFor(x => x.PesoKg)
            .InclusiveBetween(300m, 5000m)
            .WithMessage("O peso deve estar entre 300 e 5000 kg.");

        RuleFor(x => x.Preparacao)
            .IsInEnum()
            .WithMessage("O estágio de preparação informado é inválido.");

        RuleFor(x => x.UrlFoto)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.UrlFoto))
            .WithMessage("A URL da foto deve ter no máximo 500 caracteres.");
    }
}
