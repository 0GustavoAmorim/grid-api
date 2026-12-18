using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de encerramento de sessão.</summary>
public sealed class SairRequestValidator : AbstractValidator<SairRequest>
{
    public SairRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithMessage("O refresh token é obrigatório.");
    }
}
