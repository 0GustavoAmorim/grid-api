using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Application.Modulos.AuthGaragem.Mappers;

/// <summary>Métodos de extensão para mapeamento nativo entre entidades de autenticação/piloto e DTOs.</summary>
public static class PilotoMapper
{
    /// <summary>Converte uma entidade <see cref="Piloto"/> para <see cref="PilotoResponse"/>.</summary>
    public static PilotoResponse ParaResponse(this Piloto piloto)
    {
        ArgumentNullException.ThrowIfNull(piloto);

        return new PilotoResponse(
            Id: piloto.Id,
            UsuarioId: piloto.UsuarioId,
            Apelido: piloto.Apelido,
            NomeCompleto: piloto.NomeCompleto,
            UrlAvatar: piloto.UrlAvatar,
            Regiao: piloto.Regiao,
            PontuacaoElo: piloto.PontuacaoElo,
            AceitouTermoSeguranca: piloto.AceitouTermoSeguranca,
            VersaoTermoSeguranca: piloto.VersaoTermoSeguranca,
            TermoSegurancaAceitoEm: piloto.TermoSegurancaAceitoEm,
            CriadoEm: piloto.CriadoEm);
    }
}
