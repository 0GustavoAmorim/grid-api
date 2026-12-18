using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para atualizar as especificações de um carro existente na garagem.</summary>
public sealed record AtualizarCarroRequest(
    string Marca,
    string Modelo,
    int Ano,
    TipoTracao Tracao,
    int PotenciaCv,
    decimal PesoKg,
    EstagioPreparacao Preparacao,
    string? UrlFoto = null);
