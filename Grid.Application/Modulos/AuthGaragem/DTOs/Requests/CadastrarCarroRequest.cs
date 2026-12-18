using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para cadastrar um novo carro na garagem do piloto.</summary>
public sealed record CadastrarCarroRequest(
    string Marca,
    string Modelo,
    int Ano,
    TipoTracao Tracao,
    int PotenciaCv,
    decimal PesoKg,
    EstagioPreparacao Preparacao,
    string? UrlFoto = null,
    bool Principal = false);
