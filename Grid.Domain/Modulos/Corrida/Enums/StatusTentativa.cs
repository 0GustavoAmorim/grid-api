namespace Grid.Domain.Modulos.Corrida.Enums;

/// <summary>Representa o estado de verificação de uma tentativa de rota cronometrada.</summary>
public enum StatusTentativa
{
    Pendente = 1,
    Verificada = 2,
    Rejeitada = 3,
    EmDisputa = 4
}
