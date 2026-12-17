using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de cadastro com política de senha forte e Termo de Segurança.</summary>
public sealed class CadastrarRequestValidator : AbstractValidator<CadastrarRequest>
{
    public CadastrarRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("O e-mail é obrigatório.")
            .EmailAddress()
            .WithMessage("O e-mail informado não é válido.")
            .MaximumLength(256)
            .WithMessage("O e-mail deve ter no máximo 256 caracteres.");

        RuleFor(x => x.Senha)
            .NotEmpty()
            .WithMessage("A senha é obrigatória.")
            .MinimumLength(8)
            .WithMessage("A senha deve conter no mínimo 8 caracteres.")
            .MaximumLength(128)
            .WithMessage("A senha deve conter no máximo 128 caracteres.")
            .Matches("[A-Z]")
            .WithMessage("A senha deve conter ao menos uma letra maiúscula.")
            .Matches("[a-z]")
            .WithMessage("A senha deve conter ao menos uma letra minúscula.")
            .Matches("[0-9]")
            .WithMessage("A senha deve conter ao menos um dígito numérico.")
            .Matches("[^a-zA-Z0-9]")
            .WithMessage("A senha deve conter ao menos um caractere especial.");

        RuleFor(x => x.Apelido)
            .NotEmpty()
            .WithMessage("O apelido do piloto é obrigatório.")
            .MinimumLength(3)
            .WithMessage("O apelido deve conter no mínimo 3 caracteres.")
            .MaximumLength(40)
            .WithMessage("O apelido deve conter no máximo 40 caracteres.")
            .Matches("^[a-zA-Z0-9_.-]+$")
            .WithMessage("O apelido deve conter apenas letras, números, '_', '.' ou '-'.");

        RuleFor(x => x.NomeCompleto)
            .MaximumLength(120)
            .When(x => !string.IsNullOrEmpty(x.NomeCompleto))
            .WithMessage("O nome completo deve ter no máximo 120 caracteres.");

        RuleFor(x => x.Regiao)
            .MaximumLength(60)
            .When(x => !string.IsNullOrEmpty(x.Regiao))
            .WithMessage("A região deve ter no máximo 60 caracteres.");

        RuleFor(x => x.AceitouTermoSeguranca)
            .Equal(true)
            .WithMessage("É obrigatório aceitar o Termo de Segurança para cadastrar-se.");

        RuleFor(x => x.VersaoTermoSeguranca)
            .NotEmpty()
            .WithMessage("A versão do Termo de Segurança é obrigatória.")
            .Equal(TermoSegurancaConstantes.VersaoAtual)
            .WithMessage($"A versão do Termo de Segurança deve ser '{TermoSegurancaConstantes.VersaoAtual}'.");
    }
}
