using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Application.Modulos.AuthGaragem.Mappers;

/// <summary>Métodos de extensão para mapeamento nativo entre entidades da garagem e DTOs.</summary>
public static class CarroMapper
{
    /// <summary>Converte uma entidade <see cref="Carro"/> para <see cref="CarroResponse"/>.</summary>
    public static CarroResponse ParaResponse(this Carro carro)
    {
        ArgumentNullException.ThrowIfNull(carro);

        return new CarroResponse(
            Id: carro.Id,
            PilotoId: carro.PilotoId,
            Marca: carro.Marca,
            Modelo: carro.Modelo,
            Ano: carro.Ano,
            Tracao: carro.Tracao,
            PotenciaCv: carro.PotenciaCv,
            PesoKg: carro.PesoKg,
            Preparacao: carro.Preparacao,
            RelacaoPesoPotenciaKgPorCv: carro.RelacaoPesoPotenciaKgPorCv,
            RelacaoPotenciaPesoCvPorTon: carro.RelacaoPotenciaPesoCvPorTon,
            Classe: carro.Classe,
            UrlFoto: carro.UrlFoto,
            Principal: carro.Principal,
            CriadoEm: carro.CriadoEm,
            AtualizadoEm: carro.AtualizadoEm);
    }
}
