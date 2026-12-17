using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.Servicos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class PilotoServiceTests
{
    [Fact]
    public async Task ObterPerfilAtualAsync_DeveRetornarPiloto_QuandoAutenticado()
    {
        var piloto = CriarPiloto(Guid.NewGuid(), aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual);
        var service = new PilotoService(
            new PilotoRepositoryFalso(piloto),
            new UsuarioAtualFalso(piloto.Id, estaAutenticado: true));

        var resposta = await service.ObterPerfilAtualAsync(CancellationToken.None);

        Assert.Equal(piloto.Id, resposta.Id);
        Assert.Equal(piloto.Apelido, resposta.Apelido);
        Assert.True(resposta.AceitouTermoSeguranca);
    }

    [Fact]
    public async Task ObterPerfilAtualAsync_DeveLancarUnauthorizedAccessException_QuandoNaoAutenticado()
    {
        var service = new PilotoService(
            new PilotoRepositoryFalso(null),
            new UsuarioAtualFalso(Guid.Empty, estaAutenticado: false));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ObterPerfilAtualAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AceitarTermoSegurancaAsync_DeveAtualizarPiloto_QuandoVersaoAtualForAceita()
    {
        var piloto = CriarPiloto(Guid.NewGuid(), aceitouTermo: false, versao: null);
        var repo = new PilotoRepositoryFalso(piloto);
        var service = new PilotoService(repo, new UsuarioAtualFalso(piloto.Id, estaAutenticado: true));

        var resposta = await service.AceitarTermoSegurancaAsync(
            new AceitarTermoSegurancaRequest(true, TermoSegurancaConstantes.VersaoAtual),
            CancellationToken.None);

        Assert.True(resposta.AceitouTermoSeguranca);
        Assert.Equal(TermoSegurancaConstantes.VersaoAtual, resposta.VersaoTermoSeguranca);
        Assert.NotNull(resposta.TermoSegurancaAceitoEm);
        Assert.True(repo.Atualizado);
    }

    [Fact]
    public async Task AceitarTermoSegurancaAsync_DeveLancarRegraNegocioException_QuandoVersaoForInvalidaOuNaoAceita()
    {
        var piloto = CriarPiloto(Guid.NewGuid(), aceitouTermo: false, versao: null);
        var service = new PilotoService(
            new PilotoRepositoryFalso(piloto),
            new UsuarioAtualFalso(piloto.Id, estaAutenticado: true));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.AceitarTermoSegurancaAsync(
                new AceitarTermoSegurancaRequest(false, TermoSegurancaConstantes.VersaoAtual),
                CancellationToken.None));

        Assert.Equal("AUTH.TERMO_SEGURANCA_OBRIGATORIO", ex.Codigo);
    }

    private static Piloto CriarPiloto(Guid id, bool aceitouTermo, string? versao)
        => new Piloto
        {
            Id = id,
            UsuarioId = Guid.NewGuid(),
            Apelido = "PilotoGrid",
            ApelidoNormalizado = "PILOTOGRID",
            AceitouTermoSeguranca = aceitouTermo,
            VersaoTermoSeguranca = versao,
            TermoSegurancaAceitoEm = aceitouTermo ? DateTimeOffset.UtcNow : null,
            CriadoEm = DateTimeOffset.UtcNow,
            AtualizadoEm = DateTimeOffset.UtcNow
        };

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

    private sealed class PilotoRepositoryFalso : IPilotoRepository
    {
        private readonly Piloto? _piloto;

        public PilotoRepositoryFalso(Piloto? piloto) => _piloto = piloto;

        public bool Atualizado { get; private set; }

        public Task<Piloto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_piloto is not null && _piloto.Id == id ? _piloto : null);

        public Task<Piloto?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken)
            => Task.FromResult(_piloto is not null && _piloto.UsuarioId == usuarioId ? _piloto : null);

        public Task<bool> ExisteApelidoAsync(string apelidoNormalizado, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task AdicionarAsync(Piloto piloto, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task AtualizarAsync(Piloto piloto, CancellationToken cancellationToken)
        {
            Atualizado = true;
            return Task.CompletedTask;
        }
    }
}
