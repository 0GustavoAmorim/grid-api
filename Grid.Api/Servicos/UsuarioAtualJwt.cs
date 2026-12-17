using System.Security.Claims;
using Grid.Application.Comum.Interfaces;

namespace Grid.Api.Servicos;

/// <summary>Implementação de <see cref="IUsuarioAtual"/> baseada exclusivamente nas claims do token JWT autenticado.</summary>
public sealed class UsuarioAtualJwt : IUsuarioAtual
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UsuarioAtualJwt(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool EstaAutenticado => TentarObterPilotoId(out _);

    public Guid PilotoId
    {
        get
        {
            if (TentarObterPilotoId(out var pilotoId))
                return pilotoId;

            throw new UnauthorizedAccessException("Autenticação JWT obrigatória.");
        }
    }

    private bool TentarObterPilotoId(out Guid pilotoId)
    {
        pilotoId = Guid.Empty;
        var usuario = _httpContextAccessor.HttpContext?.User;
        if (usuario?.Identity?.IsAuthenticated != true)
            return false;

        var claim = usuario.FindFirst("piloto_id")?.Value
            ?? usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(claim, out pilotoId) && pilotoId != Guid.Empty;
    }
}
