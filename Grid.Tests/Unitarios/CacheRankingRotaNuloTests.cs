using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Infrastructure.Modulos.Corrida.Servicos;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class CacheRankingRotaNuloTests
{
    [Fact]
    public async Task MetodosCacheNulo_DevemRetornarNullNaLeituraECompletarSemErroNaEscrita()
    {
        var cache = new CacheRankingRotaNulo();
        var rotaId = Guid.NewGuid();

        var ranking = await cache.ObterRankingAsync(rotaId, 1, 20, null, CancellationToken.None);
        var lider = await cache.ObterLiderAsync(rotaId, ClasseCarro.A, CancellationToken.None);

        await cache.SalvarRankingAsync(rotaId, null, [], 0, CancellationToken.None);
        await cache.InvalidarRotaAsync(rotaId, ClasseCarro.A, CancellationToken.None);

        Assert.Null(ranking);
        Assert.Null(lider);
    }
}
