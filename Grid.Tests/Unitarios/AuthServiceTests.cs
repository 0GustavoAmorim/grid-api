using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Modelos;
using Grid.Application.Modulos.AuthGaragem.Servicos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task CadastrarAsync_DeveCriarUsuarioPilotoEToken_QuandoDadosForemValidos()
    {
        var usuarioRepo = new UsuarioRepositoryFalso();
        var pilotoRepo = new PilotoRepositoryFalso();
        var tokenRepo = new TokenAtualizacaoRepositoryFalso();
        var service = CriarService(usuarioRepo, pilotoRepo, tokenRepo, new SenhaHasherFalso(), new GeradorTokenFalso());

        var request = new CadastrarRequest(
            "piloto@grid.dev",
            "SenhaForte@2026",
            "Senna_Dev",
            "Piloto Teste",
            "SP",
            true,
            TermoSegurancaConstantes.VersaoAtual);

        var resposta = await service.CadastrarAsync(request, "App Android", CancellationToken.None);

        Assert.Equal("jwt-token", resposta.TokenAcesso);
        Assert.NotEmpty(resposta.RefreshToken);
        Assert.Equal("Senna_Dev", resposta.Piloto.Apelido);
        Assert.True(resposta.Piloto.AceitouTermoSeguranca);
        Assert.Single(usuarioRepo.Usuarios);
        Assert.Single(pilotoRepo.Pilotos);
        Assert.Single(tokenRepo.Tokens);
    }

    [Fact]
    public async Task CadastrarAsync_DeveLancarRegraNegocioException_QuandoTermoEmailOuApelidoForemInvalidos()
    {
        var usuarioRepo = new UsuarioRepositoryFalso();
        var pilotoRepo = new PilotoRepositoryFalso();
        var service = CriarService(usuarioRepo, pilotoRepo, new TokenAtualizacaoRepositoryFalso(), new SenhaHasherFalso(), new GeradorTokenFalso());

        var semTermo = new CadastrarRequest("a@grid.dev", "SenhaForte@2026", "Apelido1", null, null, false, TermoSegurancaConstantes.VersaoAtual);
        var exTermo = await Assert.ThrowsAsync<RegraNegocioException>(() => service.CadastrarAsync(semTermo, null, CancellationToken.None));
        Assert.Equal("AUTH.TERMO_SEGURANCA_OBRIGATORIO", exTermo.Codigo);

        usuarioRepo.Usuarios.Add(new Usuario { Id = Guid.NewGuid(), Email = "a@grid.dev", EmailNormalizado = "A@GRID.DEV", Ativo = true });
        var emailEmUso = new CadastrarRequest("a@grid.dev", "SenhaForte@2026", "Apelido1", null, null, true, TermoSegurancaConstantes.VersaoAtual);
        var exEmail = await Assert.ThrowsAsync<RegraNegocioException>(() => service.CadastrarAsync(emailEmUso, null, CancellationToken.None));
        Assert.Equal("AUTH.EMAIL_EM_USO", exEmail.Codigo);

        pilotoRepo.Pilotos.Add(new Piloto { Id = Guid.NewGuid(), UsuarioId = Guid.NewGuid(), Apelido = "Apelido1", ApelidoNormalizado = "APELIDO1" });
        var apelidoEmUso = new CadastrarRequest("b@grid.dev", "SenhaForte@2026", "apelido1", null, null, true, TermoSegurancaConstantes.VersaoAtual);
        var exApelido = await Assert.ThrowsAsync<RegraNegocioException>(() => service.CadastrarAsync(apelidoEmUso, null, CancellationToken.None));
        Assert.Equal("AUTH.APELIDO_EM_USO", exApelido.Codigo);
    }

    [Fact]
    public async Task LoginAsync_DeveExecutarVerificacaoSimuladaAntiTiming_QuandoUsuarioNaoExistir()
    {
        var hasher = new SenhaHasherFalso();
        var service = CriarService(new UsuarioRepositoryFalso(), new PilotoRepositoryFalso(), new TokenAtualizacaoRepositoryFalso(), hasher, new GeradorTokenFalso());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(new LoginRequest("inexistente@grid.dev", "Qualquer@1"), null, CancellationToken.None));

        Assert.True(hasher.VerificouSimulada);
    }

    [Fact]
    public async Task LoginAsync_DeveBloquearContaApos5FalhasConsecutivas()
    {
        var usuarioId = Guid.NewGuid();
        var usuario = new Usuario
        {
            Id = usuarioId,
            Email = "piloto@grid.dev",
            EmailNormalizado = "PILOTO@GRID.DEV",
            SenhaHash = "HASH:SenhaCorreta@1",
            Ativo = true
        };
        var piloto = new Piloto { Id = Guid.NewGuid(), UsuarioId = usuarioId, Apelido = "Piloto", ApelidoNormalizado = "PILOTO" };
        var usuarioRepo = new UsuarioRepositoryFalso { Usuarios = { usuario } };
        var pilotoRepo = new PilotoRepositoryFalso { Pilotos = { piloto } };
        var service = CriarService(usuarioRepo, pilotoRepo, new TokenAtualizacaoRepositoryFalso(), new SenhaHasherFalso(), new GeradorTokenFalso());

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(new LoginRequest("piloto@grid.dev", "SenhaErrada@1"), null, CancellationToken.None));
        }

        Assert.NotNull(usuario.BloqueadoAte);
        Assert.True(usuario.BloqueadoAte > DateTimeOffset.UtcNow);

        var exBloqueio = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.LoginAsync(new LoginRequest("piloto@grid.dev", "SenhaCorreta@1"), null, CancellationToken.None));

        Assert.Equal("AUTH.CONTA_BLOQUEADA", exBloqueio.Codigo);
    }

    [Fact]
    public async Task RenovarAsync_DeveRotacionarTokenERevogarFamiliaAoDetectarReuso()
    {
        var usuarioId = Guid.NewGuid();
        var familiaId = Guid.NewGuid();
        var usuario = new Usuario { Id = usuarioId, Email = "piloto@grid.dev", EmailNormalizado = "PILOTO@GRID.DEV", Ativo = true };
        var piloto = new Piloto { Id = Guid.NewGuid(), UsuarioId = usuarioId, Apelido = "Piloto", ApelidoNormalizado = "PILOTO" };
        var gerador = new GeradorTokenFalso();
        var tokenInicialBruto = "token-inicial";
        var tokenInicial = new TokenAtualizacao
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            FamiliaId = familiaId,
            TokenHash = gerador.CalcularHashToken(tokenInicialBruto),
            ExpiraEm = DateTimeOffset.UtcNow.AddDays(7)
        };

        var tokenRepo = new TokenAtualizacaoRepositoryFalso { Tokens = { tokenInicial } };
        var service = CriarService(
            new UsuarioRepositoryFalso { Usuarios = { usuario } },
            new PilotoRepositoryFalso { Pilotos = { piloto } },
            tokenRepo,
            new SenhaHasherFalso(),
            gerador);

        var renovado = await service.RenovarAsync(new RenovarTokenRequest(tokenInicialBruto), "Web", CancellationToken.None);

        Assert.NotEqual(tokenInicialBruto, renovado.RefreshToken);
        Assert.NotNull(tokenInicial.RevogadoEm);
        Assert.NotNull(tokenInicial.SubstituidoPorTokenHash);
        Assert.Equal(2, tokenRepo.Tokens.Count);

        // Reuso do token inicial já revogado deve revogar toda a família!
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.RenovarAsync(new RenovarTokenRequest(tokenInicialBruto), "Web", CancellationToken.None));

        Assert.Equal(familiaId, tokenRepo.UltimaFamiliaRevogada);
        Assert.All(tokenRepo.Tokens, t => Assert.NotNull(t.RevogadoEm));
    }

    [Fact]
    public async Task SairAsync_DeveRevogarRefreshTokenAtivo()
    {
        var gerador = new GeradorTokenFalso();
        var tokenBruto = "token-para-sair";
        var token = new TokenAtualizacao
        {
            Id = Guid.NewGuid(),
            UsuarioId = Guid.NewGuid(),
            FamiliaId = Guid.NewGuid(),
            TokenHash = gerador.CalcularHashToken(tokenBruto),
            ExpiraEm = DateTimeOffset.UtcNow.AddDays(7)
        };
        var tokenRepo = new TokenAtualizacaoRepositoryFalso { Tokens = { token } };
        var service = CriarService(new UsuarioRepositoryFalso(), new PilotoRepositoryFalso(), tokenRepo, new SenhaHasherFalso(), gerador);

        await service.SairAsync(new SairRequest(tokenBruto), CancellationToken.None);

        Assert.NotNull(token.RevogadoEm);
    }

    private static AuthService CriarService(
        IUsuarioRepository usuarioRepo,
        IPilotoRepository pilotoRepo,
        ITokenAtualizacaoRepository tokenRepo,
        ISenhaHasherService senhaHasher,
        IGeradorTokenAcessoService geradorToken)
        => new AuthService(usuarioRepo, pilotoRepo, tokenRepo, senhaHasher, geradorToken);

    private sealed class SenhaHasherFalso : ISenhaHasherService
    {
        public bool VerificouSimulada { get; private set; }

        public string GerarHash(Usuario usuario, string senhaPlana) => $"HASH:{senhaPlana}";

        public bool VerificarSenha(Usuario usuario, string senhaHash, string senhaFornecida, out bool precisaRehash)
        {
            precisaRehash = false;
            return senhaHash == $"HASH:{senhaFornecida}";
        }

        public void VerificarSenhaSimulada(string senhaFornecida) => VerificouSimulada = true;
    }

    private sealed class GeradorTokenFalso : IGeradorTokenAcessoService
    {
        private int _contador;

        public TokenAcessoGerado GerarTokenAcesso(Usuario usuario, Piloto piloto)
            => new("jwt-token", DateTimeOffset.UtcNow.AddMinutes(15), DateTimeOffset.UtcNow.AddDays(7));

        public string GerarTokenAtualizacaoBruto() => $"refresh-{++_contador}";

        public string CalcularHashToken(string tokenBruto) => $"SHA256:{tokenBruto}";
    }

    private sealed class UsuarioRepositoryFalso : IUsuarioRepository
    {
        public List<Usuario> Usuarios { get; } = [];

        public Task<Usuario?> ObterPorEmailNormalizadoAsync(string emailNormalizado, CancellationToken cancellationToken)
            => Task.FromResult(Usuarios.FirstOrDefault(u => u.EmailNormalizado == emailNormalizado));

        public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

        public Task<bool> ExisteEmailAsync(string emailNormalizado, CancellationToken cancellationToken)
            => Task.FromResult(Usuarios.Any(u => u.EmailNormalizado == emailNormalizado));

        public Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken)
        {
            Usuarios.Add(usuario);
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Usuario usuario, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class PilotoRepositoryFalso : IPilotoRepository
    {
        public List<Piloto> Pilotos { get; } = [];

        public Task<Piloto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(Pilotos.FirstOrDefault(p => p.Id == id));

        public Task<Piloto?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken)
            => Task.FromResult(Pilotos.FirstOrDefault(p => p.UsuarioId == usuarioId));

        public Task<bool> ExisteApelidoAsync(string apelidoNormalizado, CancellationToken cancellationToken)
            => Task.FromResult(Pilotos.Any(p => p.ApelidoNormalizado == apelidoNormalizado));

        public Task AdicionarAsync(Piloto piloto, CancellationToken cancellationToken)
        {
            Pilotos.Add(piloto);
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Piloto piloto, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class TokenAtualizacaoRepositoryFalso : ITokenAtualizacaoRepository
    {
        public List<TokenAtualizacao> Tokens { get; } = [];
        public Guid? UltimaFamiliaRevogada { get; private set; }

        public Task AdicionarAsync(TokenAtualizacao token, CancellationToken cancellationToken)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<TokenAtualizacao?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken)
            => Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash));

        public Task AtualizarAsync(TokenAtualizacao token, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task RevogarFamiliaAsync(Guid familiaId, DateTimeOffset revogadoEm, CancellationToken cancellationToken)
        {
            UltimaFamiliaRevogada = familiaId;
            foreach (var token in Tokens.Where(t => t.FamiliaId == familiaId && !t.RevogadoEm.HasValue))
            {
                token.RevogadoEm = revogadoEm;
            }
            return Task.CompletedTask;
        }
    }
}
