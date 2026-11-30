namespace Despacho.Negocio.Envios;

public sealed record PuntoSeguimiento(double Latitud, double Longitud);

public sealed record SeguimientoEnvio(
    int Id,
    string Estado,
    bool EnCurso,
    PuntoSeguimiento? Recogida,
    PuntoSeguimiento? Entrega,
    PuntoSeguimiento? Ubicacion,
    int? SegundosDesdeActualizacion,
    double? DistanciaRestanteKm,
    int? MinutosRestantes);
