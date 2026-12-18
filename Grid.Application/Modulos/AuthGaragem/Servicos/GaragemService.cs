using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;

namespace Grid.Application.Modulos.AuthGaragem.Servicos;

/// <summary>Serviço responsável pelo gerenciamento da garagem do piloto com proteção anti-IDOR.</summary>
public sealed class GaragemService : IGaragemService
{
    private readonly ICarroRepository _carroRepository;
    private readonly ICalculadoraClasseCarroService _calculadoraClasseService;
    private readonly IUsuarioAtual _usuarioAtual;

    public GaragemService(
        ICarroRepository carroRepository,
        ICalculadoraClasseCarroService calculadoraClasseService,
        IUsuarioAtual usuarioAtual)
    {
        _carroRepository = carroRepository;
        _calculadoraClasseService = calculadoraClasseService;
        _usuarioAtual = usuarioAtual;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CarroResponse>> ListarMeusCarrosAsync(CancellationToken cancellationToken)
    {
        GarantirAutenticado();
        var carros = await _carroRepository.ListarAtivosPorPilotoAsync(_usuarioAtual.PilotoId, cancellationToken);

        return carros
            .Select(carro => carro.ParaResponse())
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<CarroResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var carro = await ObterCarroDoPilotoOuFalharAsync(id, cancellationToken);
        return carro.ParaResponse();
    }

    /// <inheritdoc />
    public async Task<CarroResponse> CadastrarAsync(
        CadastrarCarroRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        GarantirAutenticado();

        var pilotoId = _usuarioAtual.PilotoId;
        var calculo = _calculadoraClasseService.Calcular(request.PotenciaCv, request.PesoKg);
        var carrosExistentes = await _carroRepository.ListarAtivosPorPilotoAsync(pilotoId, cancellationToken);

        var definirComoPrincipal = request.Principal || carrosExistentes.Count == 0;
        if (request.Principal && carrosExistentes.Count > 0)
        {
            await _carroRepository.DesmarcarPrincipaisPorPilotoAsync(pilotoId, cancellationToken);
        }

        var agora = DateTimeOffset.UtcNow;
        var carro = new Carro
        {
            Id = Guid.CreateVersion7(),
            PilotoId = pilotoId,
            Marca = request.Marca.Trim(),
            Modelo = request.Modelo.Trim(),
            Ano = request.Ano,
            Tracao = request.Tracao,
            PotenciaCv = request.PotenciaCv,
            PesoKg = request.PesoKg,
            Preparacao = request.Preparacao,
            RelacaoPesoPotenciaKgPorCv = calculo.RelacaoPesoPotenciaKgPorCv,
            RelacaoPotenciaPesoCvPorTon = calculo.RelacaoPotenciaPesoCvPorTon,
            Classe = calculo.Classe,
            UrlFoto = string.IsNullOrWhiteSpace(request.UrlFoto) ? null : request.UrlFoto.Trim(),
            Principal = definirComoPrincipal,
            Ativo = true,
            CriadoEm = agora,
            AtualizadoEm = agora
        };

        await _carroRepository.AdicionarAsync(carro, cancellationToken);
        return carro.ParaResponse();
    }

    /// <inheritdoc />
    public async Task<CarroResponse> AtualizarAsync(
        Guid id,
        AtualizarCarroRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var carro = await ObterCarroDoPilotoOuFalharAsync(id, cancellationToken);

        var calculo = _calculadoraClasseService.Calcular(request.PotenciaCv, request.PesoKg);

        carro.Marca = request.Marca.Trim();
        carro.Modelo = request.Modelo.Trim();
        carro.Ano = request.Ano;
        carro.Tracao = request.Tracao;
        carro.PotenciaCv = request.PotenciaCv;
        carro.PesoKg = request.PesoKg;
        carro.Preparacao = request.Preparacao;
        carro.RelacaoPesoPotenciaKgPorCv = calculo.RelacaoPesoPotenciaKgPorCv;
        carro.RelacaoPotenciaPesoCvPorTon = calculo.RelacaoPotenciaPesoCvPorTon;
        carro.Classe = calculo.Classe;
        carro.UrlFoto = string.IsNullOrWhiteSpace(request.UrlFoto) ? null : request.UrlFoto.Trim();
        carro.AtualizadoEm = DateTimeOffset.UtcNow;

        await _carroRepository.AtualizarAsync(carro, cancellationToken);
        return carro.ParaResponse();
    }

    /// <inheritdoc />
    public async Task DefinirPrincipalAsync(Guid id, CancellationToken cancellationToken)
    {
        var carro = await ObterCarroDoPilotoOuFalharAsync(id, cancellationToken);

        await _carroRepository.DesmarcarPrincipaisPorPilotoAsync(_usuarioAtual.PilotoId, cancellationToken);

        carro.Principal = true;
        carro.AtualizadoEm = DateTimeOffset.UtcNow;
        await _carroRepository.AtualizarAsync(carro, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RemoverAsync(Guid id, CancellationToken cancellationToken)
    {
        var carro = await ObterCarroDoPilotoOuFalharAsync(id, cancellationToken);
        var eraPrincipal = carro.Principal;

        carro.Ativo = false;
        carro.Principal = false;
        carro.AtualizadoEm = DateTimeOffset.UtcNow;
        await _carroRepository.AtualizarAsync(carro, cancellationToken);

        if (eraPrincipal)
        {
            var restantes = await _carroRepository.ListarAtivosPorPilotoAsync(_usuarioAtual.PilotoId, cancellationToken);
            if (restantes.Count > 0)
            {
                var proximoPrincipal = restantes[0];
                proximoPrincipal.Principal = true;
                proximoPrincipal.AtualizadoEm = DateTimeOffset.UtcNow;
                await _carroRepository.AtualizarAsync(proximoPrincipal, cancellationToken);
            }
        }
    }

    /// <inheritdoc />
    public SimulacaoClasseCarroResponse SimularClasse(SimularClasseCarroRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var calculo = _calculadoraClasseService.Calcular(request.PotenciaCv, request.PesoKg);
        var descricaoFaixa = calculo.Classe switch
        {
            ClasseCarro.S => "Classe S (<= 3,50 kg/cv)",
            ClasseCarro.A => "Classe A (3,51 a 5,00 kg/cv)",
            ClasseCarro.B => "Classe B (5,01 a 7,00 kg/cv)",
            ClasseCarro.C => "Classe C (7,01 a 10,00 kg/cv)",
            _ => "Classe D (> 10,00 kg/cv)"
        };

        return new SimulacaoClasseCarroResponse(
            PotenciaCv: request.PotenciaCv,
            PesoKg: request.PesoKg,
            RelacaoPesoPotenciaKgPorCv: calculo.RelacaoPesoPotenciaKgPorCv,
            RelacaoPotenciaPesoCvPorTon: calculo.RelacaoPotenciaPesoCvPorTon,
            Classe: calculo.Classe,
            DescricaoFaixa: descricaoFaixa);
    }

    private void GarantirAutenticado()
    {
        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória.");
        }
    }

    private async Task<Carro> ObterCarroDoPilotoOuFalharAsync(Guid id, CancellationToken cancellationToken)
    {
        GarantirAutenticado();

        var carro = await _carroRepository.ObterPorIdAsync(id, cancellationToken);
        if (carro is null || !carro.Ativo || carro.PilotoId != _usuarioAtual.PilotoId)
        {
            throw new RecursoNaoEncontradoException($"Carro '{id}' não encontrado.");
        }

        return carro;
    }
}
