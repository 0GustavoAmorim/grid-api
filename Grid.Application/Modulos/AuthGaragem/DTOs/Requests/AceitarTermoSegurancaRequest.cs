namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para aceite explícito da versão vigente do Termo de Segurança.</summary>
public sealed record AceitarTermoSegurancaRequest(
    bool Aceitou,
    string Versao);
