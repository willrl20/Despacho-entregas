using Despacho.Negocio.Envios;

namespace Despacho.Negocio.Navegacion;

public sealed record PasoNavegacion(
    string Instruccion,
    int Tipo,
    double DistanciaMetros,
    double DuracionSegundos,
    double Latitud,
    double Longitud);

public sealed record RutaNavegacion(
    double DistanciaMetros,
    double DuracionSegundos,
    IReadOnlyList<PuntoSeguimiento> Trazado,
    IReadOnlyList<PasoNavegacion> Pasos);

public sealed record NavegacionEnvio(
    int Id,
    string Estado,
    string Destino,
    PuntoSeguimiento PuntoDestino,
    RutaNavegacion Ruta);
