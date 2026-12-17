using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.Validadores;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class CadastrarRequestValidatorTests
{
    private readonly CadastrarRequestValidator _validator = new();

    [Fact]
    public void Validar_DeveAprovar_QuandoTodosOsCamposForemValidos()
    {
        var request = CriarRequestValido();

        var resultado = _validator.Validate(request);

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("Ab1!")]
    [InlineData("minuscula1!")]
    [InlineData("MAIUSCULA1!")]
    [InlineData("SemDigito!")]
    [InlineData("SemEspecial1")]
    public void Validar_DeveReprovar_QuandoSenhaNaoAtenderPoliticaForte(string senhaFraca)
    {
        var request = CriarRequestValido() with { Senha = senhaFraca };

        var resultado = _validator.Validate(request);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(CadastrarRequest.Senha));
    }

    [Fact]
    public void Validar_DeveReprovar_QuandoTermoNaoForAceitoOuVersaoForInvalida()
    {
        var semAceite = CriarRequestValido() with { AceitouTermoSeguranca = false };
        Assert.False(_validator.Validate(semAceite).IsValid);

        var versaoErrada = CriarRequestValido() with { VersaoTermoSeguranca = "0.9" };
        Assert.False(_validator.Validate(versaoErrada).IsValid);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("piloto com espaco")]
    [InlineData("piloto@123")]
    public void Validar_DeveReprovar_QuandoApelidoForInvalido(string apelidoInvalido)
    {
        var request = CriarRequestValido() with { Apelido = apelidoInvalido };

        var resultado = _validator.Validate(request);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(CadastrarRequest.Apelido));
    }

    private static CadastrarRequest CriarRequestValido()
        => new(
            Email: "piloto@grid.dev",
            Senha: "SenhaForte@2026",
            Apelido: "Senna_Dev",
            NomeCompleto: "Piloto Teste",
            Regiao: "SP",
            AceitouTermoSeguranca: true,
            VersaoTermoSeguranca: TermoSegurancaConstantes.VersaoAtual);
}
