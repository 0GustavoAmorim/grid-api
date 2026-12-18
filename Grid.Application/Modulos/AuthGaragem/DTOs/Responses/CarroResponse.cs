using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

/// <summary>Dados públicos de um carro cadastrado na garagem do piloto.</summary>
public sealed record CarroResponse(
    Guid Id,
    Guid PilotoId,
    string Marca,
    string Modelo,
    int Ano,
    TipoTracao Tracao,
    int PotenciaCv,
    decimal PesoKg,
    EstagioPreparacao Preparacao,
    decimal RelacaoPesoPotenciaKgPorCv,
    decimal RelacaoPotenciaPesoCvPorTon,
    ClasseCarro Classe,
    string? UrlFoto,
    bool Principal,
    DateTimeOffset CriadoEm,
    DateTimeOffset AtualizadoEm);
