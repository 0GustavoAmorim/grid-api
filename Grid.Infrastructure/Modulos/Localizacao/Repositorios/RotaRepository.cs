using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.Localizacao.Repositorios;

/// <summary>Implementação EF Core do repositório de rotas cronometradas.</summary>
public sealed class RotaRepository : IRotaRepository
{
    private readonly AppDbContext _dbContext;

    public RotaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResultadoPaginado<RotaResumoLeitura>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken)
    {
        var consulta = _dbContext.Rotas
            .AsNoTracking()
            .Where(r => r.Publica);

        var totalItens = await consulta.CountAsync(cancellationToken);

        var itens = await consulta
            .OrderByDescending(r => r.Oficial)
            .ThenBy(r => r.Nome)
            .ThenBy(r => r.Id)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .Select(r => new RotaResumoLeitura(
                r.Id,
                r.Nome,
                r.DistanciaMetros,
                r.PontoLargada,
                r.PontoChegada,
                r.NomeLocalLargada,
                r.NomeLocalChegada,
                r.Oficial,
                r.Cidade,
                r.Estado,
                r.CriadoEm))
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<RotaResumoLeitura>(itens, pagina, tamanhoPagina, totalItens);
    }

    public async Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Rotas
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }
}
