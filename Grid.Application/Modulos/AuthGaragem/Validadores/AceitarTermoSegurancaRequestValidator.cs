using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de aceite do Termo de Segurança.</summary>
public sealed class AceitarTermoSegurancaRequestValidator : AbstractValidator<AceitarTermoSegurancaRequest>
{
    public AceitarTermoSegurancaRequestValidator()
    {
        RuleFor(x => x.Aceitou)
            .Equal(true)
            .WithMessage("É obrigatório aceitar o Termo de Segurança.");

        RuleFor(x => x.Versao)
            .NotEmpty()
            .WithMessage("A versão do Termo de Segurança é obrigatória.")
            .Equal(TermoSegurancaConstantes.VersaoAtual)
            .WithMessage($"A versão do Termo de Segurança deve ser '{TermoSegurancaConstantes.VersaoAtual}'.");
    }
}
