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
        return CalcularDistanciaHaversineMetros(
            origem.Latitude,
            origem.Longitude,
            destino.Latitude,
            destino.Longitude);
    }

    internal static double CalcularDistanciaHaversineMetros(
        double latitudeOrigem,
        double longitudeOrigem,
        double latitudeDestino,
        double longitudeDestino)
    {
        var lat1 = GrausParaRadianos(latitudeOrigem);
        var lat2 = GrausParaRadianos(latitudeDestino);
        var deltaLat = GrausParaRadianos(latitudeDestino - latitudeOrigem);
        var deltaLon = GrausParaRadianos(longitudeDestino - longitudeOrigem);

        var a = Math.Sin(deltaLat / 2.0) * Math.Sin(deltaLat / 2.0)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(deltaLon / 2.0) * Math.Sin(deltaLon / 2.0);
        var aLimitado = Math.Clamp(a, 0.0, 1.0);
        var c = 2.0 * Math.Atan2(Math.Sqrt(aLimitado), Math.Sqrt(1.0 - aLimitado));

        return RaioTerraMetros * c;
    }

    private static double GrausParaRadianos(double graus) => graus * (Math.PI / 180.0);
}
