using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

namespace Grid.Application.Modulos.AuthGaragem.Validadores;

/// <summary>Validador da requisição de renovação de token.</summary>
public sealed class RenovarTokenRequestValidator : AbstractValidator<RenovarTokenRequest>
{
    public RenovarTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithMessage("O refresh token é obrigatório.");
    }
}
