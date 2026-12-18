using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;

namespace Grid.Application.Modulos.AuthGaragem.Servicos;

/// <summary>Serviço responsável pelo ciclo completo de autenticação, bloqueio, rotação e revogação de tokens.</summary>
public sealed class AuthService : IAuthService
{
    private const int MaximoTentativasFalhasLogin = 5;
    private const int MinutosBloqueioLogin = 15;

    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPilotoRepository _pilotoRepository;
    private readonly ITokenAtualizacaoRepository _tokenAtualizacaoRepository;
    private readonly ISenhaHasherService _senhaHasher;
    private readonly IGeradorTokenAcessoService _geradorToken;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        IPilotoRepository pilotoRepository,
        ITokenAtualizacaoRepository tokenAtualizacaoRepository,
        ISenhaHasherService senhaHasher,
        IGeradorTokenAcessoService geradorToken)
    {
        _usuarioRepository = usuarioRepository;
        _pilotoRepository = pilotoRepository;
        _tokenAtualizacaoRepository = tokenAtualizacaoRepository;
        _senhaHasher = senhaHasher;
        _geradorToken = geradorToken;
    }

    /// <inheritdoc />
    public async Task<AuthResponse> CadastrarAsync(
        CadastrarRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.AceitouTermoSeguranca || request.VersaoTermoSeguranca != TermoSegurancaConstantes.VersaoAtual)
        {
            throw new RegraNegocioException(
                "AUTH.TERMO_SEGURANCA_OBRIGATORIO",
                $"É obrigatório aceitar a versão vigente ({TermoSegurancaConstantes.VersaoAtual}) do Termo de Segurança.");
        }

        var emailLimpo = request.Email.Trim();
        var emailNormalizado = emailLimpo.ToUpperInvariant();
        if (await _usuarioRepository.ExisteEmailAsync(emailNormalizado, cancellationToken))
        {
            throw new RegraNegocioException(
                "AUTH.EMAIL_EM_USO",
                "Já existe uma conta cadastrada com este e-mail.");
        }

        var apelidoLimpo = request.Apelido.Trim();
        var apelidoNormalizado = apelidoLimpo.ToUpperInvariant();
        if (await _pilotoRepository.ExisteApelidoAsync(apelidoNormalizado, cancellationToken))
        {
            throw new RegraNegocioException(
                "AUTH.APELIDO_EM_USO",
                "Este apelido já está em uso por outro piloto.");
        }

        var agora = DateTimeOffset.UtcNow;
        var usuario = new Usuario
        {
            Id = Guid.CreateVersion7(),
            Email = emailLimpo,
            EmailNormalizado = emailNormalizado,
            Ativo = true,
            CriadoEm = agora,
            AtualizadoEm = agora
        };
        usuario.SenhaHash = _senhaHasher.GerarHash(usuario, request.Senha);

        var piloto = new Piloto
        {
            Id = Guid.CreateVersion7(),
            UsuarioId = usuario.Id,
            Apelido = apelidoLimpo,
            ApelidoNormalizado = apelidoNormalizado,
            NomeCompleto = string.IsNullOrWhiteSpace(request.NomeCompleto) ? null : request.NomeCompleto.Trim(),
            Regiao = string.IsNullOrWhiteSpace(request.Regiao) ? null : request.Regiao.Trim(),
            PontuacaoElo = 1200,
            AceitouTermoSeguranca = true,
            VersaoTermoSeguranca = TermoSegurancaConstantes.VersaoAtual,
            TermoSegurancaAceitoEm = agora,
            CriadoEm = agora,
            AtualizadoEm = agora
        };

        await _usuarioRepository.AdicionarAsync(usuario, cancellationToken);
        await _pilotoRepository.AdicionarAsync(piloto, cancellationToken);

        return await EmitirSessaoAsync(usuario, piloto, Guid.CreateVersion7(), dispositivoInfo, agora, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var emailNormalizado = request.Email.Trim().ToUpperInvariant();
        var usuario = await _usuarioRepository.ObterPorEmailNormalizadoAsync(emailNormalizado, cancellationToken);
        var agora = DateTimeOffset.UtcNow;

        if (usuario is null)
        {
            _senhaHasher.VerificarSenhaSimulada(request.Senha);
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        if (!usuario.Ativo)
        {
            _senhaHasher.VerificarSenhaSimulada(request.Senha);
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        if (usuario.BloqueadoAte.HasValue && usuario.BloqueadoAte.Value > agora)
        {
            throw new RegraNegocioException(
                "AUTH.CONTA_BLOQUEADA",
                "Conta temporariamente bloqueada por excesso de tentativas inválidas. Tente novamente mais tarde.");
        }

        if (!_senhaHasher.VerificarSenha(usuario, usuario.SenhaHash, request.Senha, out var precisaRehash))
        {
            usuario.TentativasFalhasLogin += 1;
            if (usuario.TentativasFalhasLogin >= MaximoTentativasFalhasLogin)
            {
                usuario.BloqueadoAte = agora.AddMinutes(MinutosBloqueioLogin);
                usuario.TentativasFalhasLogin = 0;
            }

            usuario.AtualizadoEm = agora;
            await _usuarioRepository.AtualizarAsync(usuario, cancellationToken);
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        if (usuario.TentativasFalhasLogin > 0 || usuario.BloqueadoAte.HasValue || precisaRehash)
        {
            usuario.TentativasFalhasLogin = 0;
            usuario.BloqueadoAte = null;
            if (precisaRehash)
            {
                usuario.SenhaHash = _senhaHasher.GerarHash(usuario, request.Senha);
            }

            usuario.AtualizadoEm = agora;
            await _usuarioRepository.AtualizarAsync(usuario, cancellationToken);
        }

        var piloto = await _pilotoRepository.ObterPorUsuarioIdAsync(usuario.Id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Perfil de piloto não encontrado para este usuário.");

        return await EmitirSessaoAsync(usuario, piloto, Guid.CreateVersion7(), dispositivoInfo, agora, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthResponse> RenovarAsync(
        RenovarTokenRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tokenHash = _geradorToken.CalcularHashToken(request.RefreshToken);
        var tokenAtual = await _tokenAtualizacaoRepository.ObterPorHashAsync(tokenHash, cancellationToken);
        var agora = DateTimeOffset.UtcNow;

        if (tokenAtual is null)
        {
            throw new UnauthorizedAccessException("Token de atualização inválido.");
        }

        if (tokenAtual.RevogadoEm.HasValue)
        {
            await _tokenAtualizacaoRepository.RevogarFamiliaAsync(tokenAtual.FamiliaId, agora, cancellationToken);
            throw new UnauthorizedAccessException("Reutilização de token de atualização detectada. Sessão revogada por segurança.");
        }

        if (tokenAtual.ExpiraEm <= agora)
        {
            throw new UnauthorizedAccessException("Token de atualização expirado.");
        }

        var usuario = await _usuarioRepository.ObterPorIdAsync(tokenAtual.UsuarioId, cancellationToken);
        if (usuario is null || !usuario.Ativo)
        {
            throw new UnauthorizedAccessException("Usuário inválido ou inativo.");
        }

        var piloto = await _pilotoRepository.ObterPorUsuarioIdAsync(usuario.Id, cancellationToken)
            ?? throw new UnauthorizedAccessException("Perfil de piloto não encontrado.");

        var novoRefreshTokenBruto = _geradorToken.GerarTokenAtualizacaoBruto();
        var novoRefreshTokenHash = _geradorToken.CalcularHashToken(novoRefreshTokenBruto);

        tokenAtual.RevogadoEm = agora;
        tokenAtual.SubstituidoPorTokenHash = novoRefreshTokenHash;
        tokenAtual.AtualizadoEm = agora;
        await _tokenAtualizacaoRepository.AtualizarAsync(tokenAtual, cancellationToken);

        return await PersistirEConstruirRespostaAsync(
            usuario,
            piloto,
            tokenAtual.FamiliaId,
            novoRefreshTokenBruto,
            novoRefreshTokenHash,
            dispositivoInfo,
            agora,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task SairAsync(SairRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tokenHash = _geradorToken.CalcularHashToken(request.RefreshToken);
        var token = await _tokenAtualizacaoRepository.ObterPorHashAsync(tokenHash, cancellationToken);

        if (token is not null && !token.RevogadoEm.HasValue)
        {
            var agora = DateTimeOffset.UtcNow;
            token.RevogadoEm = agora;
            token.AtualizadoEm = agora;
            await _tokenAtualizacaoRepository.AtualizarAsync(token, cancellationToken);
        }
    }

    private async Task<AuthResponse> EmitirSessaoAsync(
        Usuario usuario,
        Piloto piloto,
        Guid familiaId,
        string? dispositivoInfo,
        DateTimeOffset agora,
        CancellationToken cancellationToken)
    {
        var refreshTokenBruto = _geradorToken.GerarTokenAtualizacaoBruto();
        var refreshTokenHash = _geradorToken.CalcularHashToken(refreshTokenBruto);

        return await PersistirEConstruirRespostaAsync(
            usuario,
            piloto,
            familiaId,
            refreshTokenBruto,
            refreshTokenHash,
            dispositivoInfo,
            agora,
            cancellationToken);
    }

    private async Task<AuthResponse> PersistirEConstruirRespostaAsync(
        Usuario usuario,
        Piloto piloto,
        Guid familiaId,
        string refreshTokenBruto,
        string refreshTokenHash,
        string? dispositivoInfo,
        DateTimeOffset agora,
        CancellationToken cancellationToken)
    {
        var tokenAcesso = _geradorToken.GerarTokenAcesso(usuario, piloto);

        var registroToken = new TokenAtualizacao
        {
            Id = Guid.CreateVersion7(),
            UsuarioId = usuario.Id,
            FamiliaId = familiaId,
            TokenHash = refreshTokenHash,
            ExpiraEm = tokenAcesso.RefreshTokenExpiraEm,
            DispositivoInfo = LimitarDispositivoInfo(dispositivoInfo),
            CriadoEm = agora,
            AtualizadoEm = agora
        };

        await _tokenAtualizacaoRepository.AdicionarAsync(registroToken, cancellationToken);

        return new AuthResponse(
            TokenAcesso: tokenAcesso.TokenAcesso,
            TokenAcessoExpiraEm: tokenAcesso.TokenAcessoExpiraEm,
            RefreshToken: refreshTokenBruto,
            RefreshTokenExpiraEm: tokenAcesso.RefreshTokenExpiraEm,
            Piloto: piloto.ParaResponse());
    }

    private static string? LimitarDispositivoInfo(string? dispositivoInfo)
    {
        if (string.IsNullOrWhiteSpace(dispositivoInfo))
            return null;

        var limpo = dispositivoInfo.Trim();
        return limpo.Length > 200 ? limpo[..200] : limpo;
    }
}
