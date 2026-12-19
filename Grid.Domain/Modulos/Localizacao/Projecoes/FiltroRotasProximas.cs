namespace Grid.Domain.Modulos.Localizacao.Projecoes;

/// <summary>Critério geoespacial para filtrar rotas públicas próximas a uma coordenada dentro de um raio em metros.</summary>
public sealed record FiltroRotasProximas(double Latitude, double Longitude, double RaioMetros);
