using System.Security.Claims;
using Grid.Application.Comum.Interfaces;

namespace Grid.Api.Servicos;

/// <summary>
/// Implementação de IUsuarioAtual que aceita o header X-Dev-Piloto-Id em ambiente Development
/// enquanto a autenticação JWT (Fatia 5) ainda não substitui o fluxo de desenvolvimento.
/// </summary>
public sealed class UsuarioAtualDesenvolvimento(
    IHttpContextAccessor httpContextAccessor,
    IHostEnvironment environment) : IUsuarioAtual
{
    public const string CabecalhoPilotoDev = "X-Dev-Piloto-Id";

    public bool EstaAutenticado => TentarObterPilotoId(out _);

    public Guid PilotoId
    {
        get
        {
            if (TentarObterPilotoId(out var pilotoId))
                return pilotoId;

            throw new UnauthorizedAccessException(
                $"Piloto não identificado. Em ambiente de desenvolvimento, informe o cabeçalho '{CabecalhoPilotoDev}' com um GUID válido.");
        }
    }

    private bool TentarObterPilotoId(out Guid pilotoId)
    {
        pilotoId = Guid.Empty;
        var contexto = httpContextAccessor.HttpContext;
        if (contexto is null)
            return false;

        var claim = contexto.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(claim, out pilotoId))
            return true;

        if (environment.IsDevelopment()
            && contexto.Request.Headers.TryGetValue(CabecalhoPilotoDev, out var valores)
            && Guid.TryParse(valores.FirstOrDefault(), out pilotoId))
        {
            return true;
        }

        return false;
    }
}
