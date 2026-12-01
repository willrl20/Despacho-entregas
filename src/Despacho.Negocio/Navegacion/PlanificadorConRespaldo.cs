using Despacho.Core.Comun;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Navegacion;

// Pide la ruta al servicio principal (OpenRouteService). Si falla por cualquier motivo
// (clave, cuota, red), se la pide al de respaldo (OSRM) para que el repartidor no se quede sin guía.
public sealed class PlanificadorConRespaldo : IPlanificadorRutas
{
    private readonly IPlanificadorRutas _principal;
    private readonly IPlanificadorRutas _respaldo;
    private readonly ILogger _logger;

    public PlanificadorConRespaldo(IPlanificadorRutas principal, IPlanificadorRutas respaldo, ILogger<PlanificadorConRespaldo>? logger = null)
    {
        _principal = principal;
        _respaldo = respaldo;
        _logger = logger ?? NullLogger<PlanificadorConRespaldo>.Instance;
    }

    public async Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino)
    {
        var principal = await _principal.CalcularAsync(latitudOrigen, longitudOrigen, latitudDestino, longitudDestino);
        if (principal.Exito)
            return principal;

        _logger.LogWarning("La ruta principal falló ({Motivo}). Se usa el servicio de respaldo.", principal.Error);

        var respaldo = await _respaldo.CalcularAsync(latitudOrigen, longitudOrigen, latitudDestino, longitudDestino);
        if (respaldo.Exito)
            return respaldo;

        _logger.LogWarning("El servicio de respaldo tampoco dio ruta ({Motivo}).", respaldo.Error);

        // Si alguno de los dos dice que no hay calle hasta el punto, ese es el mensaje más útil.
        if (respaldo.Error == PlanificadorOpenRouteService.MensajeSinRuta || principal.Error == PlanificadorOpenRouteService.MensajeSinRuta)
            return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeSinRuta);
        return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible);
    }
}
