using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Application.Modulos.Corrida.Mappers;

/// <summary>Métodos de extensão para mapeamento nativo entre projeções de ranking e DTOs.</summary>
public static class RankingRotaMapper
{
    /// <summary>Converte um <see cref="ItemRankingRotaLeitura"/> para <see cref="ItemRankingRotaResponse"/>.</summary>
    public static ItemRankingRotaResponse ParaResponse(this ItemRankingRotaLeitura item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new ItemRankingRotaResponse(
            Posicao: item.Posicao,
            EhLider: item.Posicao == 1,
            TentativaId: item.TentativaId,
            PilotoId: item.PilotoId,
            ApelidoPiloto: item.ApelidoPiloto,
            TempoTotalSegundos: Math.Round(item.TempoTotal.TotalSeconds, 3),
            TempoTotalFormatado: FormatarTempo(item.TempoTotal),
            VelocidadeMediaKmh: item.VelocidadeMediaKmh,
            VelocidadeMaximaKmh: item.VelocidadeMaximaKmh,
            ZeroACemSegundos: item.ZeroACemSegundos,
            RegistradaEm: item.RegistradaEm,
            ClasseCarro: item.ClasseCarro,
            ModeloCarro: item.ModeloCarro);
    }

    /// <summary>Converte um <see cref="MelhorTentativaPilotoLeitura"/> para <see cref="MelhorTentativaPilotoResponse"/>.</summary>
    public static MelhorTentativaPilotoResponse ParaMelhorTentativaResponse(this MelhorTentativaPilotoLeitura leitura)
    {
        ArgumentNullException.ThrowIfNull(leitura);

        return new MelhorTentativaPilotoResponse(
            PosicaoPessoal: leitura.PosicaoPessoal,
            TentativaId: leitura.TentativaId,
            TempoTotalSegundos: Math.Round(leitura.TempoTotal.TotalSeconds, 3),
            TempoTotalFormatado: FormatarTempo(leitura.TempoTotal),
            VelocidadeMediaKmh: leitura.VelocidadeMediaKmh,
            VelocidadeMaximaKmh: leitura.VelocidadeMaximaKmh,
            ZeroACemSegundos: leitura.ZeroACemSegundos,
            RegistradaEm: leitura.RegistradaEm,
            ClasseCarro: leitura.ClasseCarro,
            ModeloCarro: leitura.ModeloCarro);
    }

    private static string FormatarTempo(TimeSpan tempo)
    {
        if (tempo.TotalHours >= 1.0)
        {
            return $"{(int)tempo.TotalHours:D2}:{tempo.Minutes:D2}:{tempo.Seconds:D2}.{tempo.Milliseconds:D3}";
        }

        return $"{tempo.Minutes:D2}:{tempo.Seconds:D2}.{tempo.Milliseconds:D3}";
    }
}
