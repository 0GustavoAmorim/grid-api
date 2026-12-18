using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.Servicos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class GaragemServiceTests
{
    private readonly Guid _pilotoA = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
    private readonly Guid _pilotoB = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2");

    [Fact]
    public async Task CadastrarAsync_DeveDefinirPrimeiroCarroComoPrincipalECalcularClasse()
    {
        var repo = new CarroRepositoryFalso();
        var service = CriarService(repo, _pilotoA);

        var primeiro = await service.CadastrarAsync(
            new CadastrarCarroRequest("Honda", "Civic Si", 2008, TipoTracao.FWD, 200, 1300m, EstagioPreparacao.Original, null, false),
            CancellationToken.None);

        Assert.True(primeiro.Principal);
        Assert.Equal(ClasseCarro.B, primeiro.Classe);
        Assert.Equal(6.500m, primeiro.RelacaoPesoPotenciaKgPorCv);

        var segundo = await service.CadastrarAsync(
            new CadastrarCarroRequest("Porsche", "911 GT3", 2023, TipoTracao.RWD, 510, 1435m, EstagioPreparacao.Pista, null, true),
            CancellationToken.None);

        Assert.True(segundo.Principal);
        Assert.Equal(ClasseCarro.S, segundo.Classe);
        Assert.False(repo.Carros.Single(c => c.Id == primeiro.Id).Principal);
    }

    [Fact]
    public async Task RemoverAsync_DeveDesativarCarroEPromoverProximoParaPrincipal()
    {
        var repo = new CarroRepositoryFalso();
        var service = CriarService(repo, _pilotoA);

        var primeiro = await service.CadastrarAsync(
            new CadastrarCarroRequest("VW", "Golf GTI", 2019, TipoTracao.FWD, 230, 1380m, EstagioPreparacao.Original, null, true),
            CancellationToken.None);
        var segundo = await service.CadastrarAsync(
            new CadastrarCarroRequest("Subaru", "WRX STI", 2018, TipoTracao.AWD, 310, 1520m, EstagioPreparacao.Stage1, null, false),
            CancellationToken.None);

        await service.RemoverAsync(primeiro.Id, CancellationToken.None);

        var carroRemovido = repo.Carros.Single(c => c.Id == primeiro.Id);
        var carroPromovido = repo.Carros.Single(c => c.Id == segundo.Id);

        Assert.False(carroRemovido.Ativo);
        Assert.False(carroRemovido.Principal);
        Assert.True(carroPromovido.Principal);
    }

    [Fact]
    public async Task OperacoesPorId_DevemBloquearAcessoAntiIdor_QuandoCarroPertencerAOutroPiloto()
    {
        var repo = new CarroRepositoryFalso();
        var servicePilotoA = CriarService(repo, _pilotoA);
        var servicePilotoB = CriarService(repo, _pilotoB);

        var carroDeA = await servicePilotoA.CadastrarAsync(
            new CadastrarCarroRequest("BMW", "M3", 2022, TipoTracao.RWD, 480, 1730m, EstagioPreparacao.Original, null, true),
            CancellationToken.None);

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePilotoB.ObterPorIdAsync(carroDeA.Id, CancellationToken.None));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePilotoB.AtualizarAsync(
                carroDeA.Id,
                new AtualizarCarroRequest("BMW", "M3", 2022, TipoTracao.RWD, 500, 1700m, EstagioPreparacao.Stage1, null),
                CancellationToken.None));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePilotoB.DefinirPrincipalAsync(carroDeA.Id, CancellationToken.None));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePilotoB.RemoverAsync(carroDeA.Id, CancellationToken.None));
    }

    [Fact]
    public void SimularClasse_DeveCalcularSemExigirAutenticacao()
    {
        var service = new GaragemService(
            new CarroRepositoryFalso(),
            new CalculadoraClasseCarroService(),
            new UsuarioAtualFalso(Guid.Empty, estaAutenticado: false));

        var simulacao = service.SimularClasse(new SimularClasseCarroRequest(300, 1500m));

        Assert.Equal(ClasseCarro.A, simulacao.Classe);
        Assert.Equal(5.000m, simulacao.RelacaoPesoPotenciaKgPorCv);
        Assert.Equal(200.00m, simulacao.RelacaoPotenciaPesoCvPorTon);
    }

    private static GaragemService CriarService(CarroRepositoryFalso repo, Guid pilotoId)
        => new GaragemService(
            repo,
            new CalculadoraClasseCarroService(),
            new UsuarioAtualFalso(pilotoId, estaAutenticado: true));

    private sealed class UsuarioAtualFalso : IUsuarioAtual
    {
        public UsuarioAtualFalso(Guid pilotoId, bool estaAutenticado)
        {
            PilotoId = pilotoId;
            EstaAutenticado = estaAutenticado;
        }

        public Guid PilotoId { get; }
        public bool EstaAutenticado { get; }
    }

    private sealed class CarroRepositoryFalso : ICarroRepository
    {
        public List<Carro> Carros { get; } = [];

        public Task<IReadOnlyList<Carro>> ListarAtivosPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Carro>>(
                Carros.Where(c => c.PilotoId == pilotoId && c.Ativo)
                    .OrderByDescending(c => c.Principal)
                    .ThenBy(c => c.CriadoEm)
                    .ToArray());

        public Task<Carro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(Carros.FirstOrDefault(c => c.Id == id));

        public Task<Carro?> ObterPrincipalPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
            => Task.FromResult(Carros.FirstOrDefault(c => c.PilotoId == pilotoId && c.Ativo && c.Principal));

        public Task AdicionarAsync(Carro carro, CancellationToken cancellationToken)
        {
            Carros.Add(carro);
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Carro carro, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task DesmarcarPrincipaisPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
        {
            foreach (var carro in Carros.Where(c => c.PilotoId == pilotoId && c.Ativo && c.Principal))
            {
                carro.Principal = false;
            }
            return Task.CompletedTask;
        }
    }
}
