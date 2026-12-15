using Grid.Application.Modulos.Corrida.DTOs.Requests;

namespace Grid.Application.Modulos.Corrida.Servicos;

/// <summary>Utilitário interno para cálculos de distância geográfica usando a fórmula de Haversine.</summary>
internal static class DistanciaGeograficaHelper
{
    private const double RaioTerraMetros = 6_371_000.0;

    internal static double CalcularDistanciaHaversineMetros(
        PontoTelemetriaRequest origem,
        PontoTelemetriaRequest destino)
    {
        var lat1 = GrausParaRadianos(origem.Latitude);
        var lat2 = GrausParaRadianos(destino.Latitude);
        var deltaLat = GrausParaRadianos(destino.Latitude - origem.Latitude);
        var deltaLon = GrausParaRadianos(destino.Longitude - origem.Longitude);

        var a = Math.Sin(deltaLat / 2.0) * Math.Sin(deltaLat / 2.0)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(deltaLon / 2.0) * Math.Sin(deltaLon / 2.0);
        var aLimitado = Math.Clamp(a, 0.0, 1.0);
        var c = 2.0 * Math.Atan2(Math.Sqrt(aLimitado), Math.Sqrt(1.0 - aLimitado));

        return RaioTerraMetros * c;
    }

    private static double GrausParaRadianos(double graus) => graus * (Math.PI / 180.0);
}
