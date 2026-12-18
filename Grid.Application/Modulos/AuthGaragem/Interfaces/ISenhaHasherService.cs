using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato para hash e verificação segura de senhas com proteção anti-timing.</summary>
public interface ISenhaHasherService
{
    /// <summary>Gera o hash seguro da senha do usuário.</summary>
    string GerarHash(Usuario usuario, string senha);

    /// <summary>Verifica se a senha informada corresponde ao hash armazenado.</summary>
    bool VerificarSenha(Usuario usuario, string senhaHash, string senhaFornecida, out bool precisaRehash);

    /// <summary>Executa uma verificação PBKDF2 simulada quando o usuário não existe para mitigar ataques de tempo.</summary>
    void VerificarSenhaSimulada(string senhaFornecida);
}
