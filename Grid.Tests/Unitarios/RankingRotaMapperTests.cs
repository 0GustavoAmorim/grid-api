using Grid.Application.Modulos.Corrida.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RankingRotaMapperTests
{
    [Fact]
    public void ParaResponse_DeveMapearLiderComEhLiderTrueEFormatarTempoMenorQueUmaHora()
    {
        var registradaEm = new DateTimeOffset(2026, 12, 16, 14, 0, 0, TimeSpan.Zero);
        var item = new ItemRankingRotaLeitura(
            Posicao: 1,
            TentativaId: Guid.Parse("11111111-1111-4111-8111-111111111111"),
            PilotoId: Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"),
            ApelidoPiloto: "SennaDev",
            TempoTotal: new TimeSpan(0, 0, 1, 23, 456),
            VelocidadeMediaKmh: 112.5,
            VelocidadeMaximaKmh: 178.9,
            ZeroACemSegundos: 4.85,
            RegistradaEm: registradaEm,
            ClasseCarro: ClasseCarro.A,
            ModeloCarro: "Porsche 911 GT3");

        var response = item.ParaResponse();

        Assert.Equal(1, response.Posicao);
        Assert.True(response.EhLider);
        Assert.Equal(ClasseCarro.A, response.ClasseCarro);
        Assert.Equal("Porsche 911 GT3", response.ModeloCarro);
        Assert.Equal(item.TentativaId, response.TentativaId);
        Assert.Equal(item.PilotoId, response.PilotoId);
        Assert.Equal("SennaDev", response.ApelidoPiloto);
        Assert.Equal(83.456, response.TempoTotalSegundos);
        Assert.Equal("01:23.456", response.TempoTotalFormatado);
        Assert.Equal(112.5, response.VelocidadeMediaKmh);
        Assert.Equal(178.9, response.VelocidadeMaximaKmh);
        Assert.Equal(4.85, response.ZeroACemSegundos);
        Assert.Equal(registradaEm, response.RegistradaEm);
    }

    [Fact]
    public void ParaResponse_DeveMapearNaoLiderComEhLiderFalseEFormatarTempoMaiorOuIgualAUmaHora()
    {
        var item = new ItemRankingRotaLeitura(
            Posicao: 2,
            TentativaId: Guid.NewGuid(),
            PilotoId: Guid.NewGuid(),
            ApelidoPiloto: null,
            TempoTotal: new TimeSpan(0, 1, 5, 9, 12),
            VelocidadeMediaKmh: 85.0,
            VelocidadeMaximaKmh: 140.0,
            ZeroACemSegundos: null,
            RegistradaEm: DateTimeOffset.UtcNow,
            ClasseCarro: null,
            ModeloCarro: null);

        var response = item.ParaResponse();

        Assert.Equal(2, response.Posicao);
        Assert.False(response.EhLider);
        Assert.Null(response.ApelidoPiloto);
        Assert.Equal(3909.012, response.TempoTotalSegundos);
        Assert.Equal("01:05:09.012", response.TempoTotalFormatado);
        Assert.Null(response.ZeroACemSegundos);
    }
}
