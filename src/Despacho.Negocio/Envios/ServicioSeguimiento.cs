using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Envios;

public sealed class ServicioSeguimiento : IServicioSeguimiento
{
    private readonly NegocioDbContext _db;
    private readonly IReloj _reloj;
    private readonly ILogger _logger;

    public const string MensajeNoEsTuEnvio = "No eres el repartidor de este envío.";
    public const string MensajeEstadoNoPermite = "Solo puedes compartir tu ubicación mientras el envío está asignado o en ruta.";
    public const string MensajeCoordenadasInvalidas = "La ubicación no es válida. La latitud va de -90 a 90 y la longitud de -180 a 180.";
    public const string MensajeNoPuedesVerSeguimiento = "No puedes ver el seguimiento de este envío.";
    public const string MensajeIntenteDeNuevo = "No pudimos guardar tu ubicación. Inténtalo de nuevo.";

    private const int IntentosPorConflicto = 5;

    public ServicioSeguimiento(NegocioDbContext db, IReloj reloj, ILogger<ServicioSeguimiento>? logger = null)
    {
        _db = db;
        _reloj = reloj;
        _logger = logger ?? NullLogger<ServicioSeguimiento>.Instance;
    }

    public async Task<Resultado> ActualizarUbicacionAsync(int repartidorId, int envioId, double? latitud, double? longitud)
    {
        if (!CoordenadasValidas(latitud, longitud))
            return Resultado.Falla(MensajeCoordenadasInvalidas);

        for (var intento = 0; intento < IntentosPorConflicto; intento++)
        {
            if (intento > 0)
                _db.ChangeTracker.Clear();

            var envio = await _db.Envios.FindAsync(envioId);
            if (envio == null || envio.RepartidorId != repartidorId)
                return Resultado.Falla(MensajeNoEsTuEnvio);

            if (!EstaEnCurso(envio.Estado))
                return Resultado.Falla(MensajeEstadoNoPermite);

            envio.UbicacionLatitud = latitud;
            envio.UbicacionLongitud = longitud;
            envio.UbicacionActualizadaEnUtc = _reloj.AhoraUtc;

            try
            {
                await _db.SaveChangesAsync();
                return Resultado.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
            }
            catch (DbUpdateException excepcion)
            {
                _logger.LogWarning(excepcion, "No se pudo guardar la ubicación del envío {EnvioId}.", envioId);
                return Resultado.Falla(MensajeIntenteDeNuevo);
            }
        }

        return Resultado.Falla(MensajeIntenteDeNuevo);
    }

    public async Task<Resultado<SeguimientoEnvio>> VerSeguimientoAsync(int clienteId, int envioId)
    {
        var envio = await _db.Envios.AsNoTracking().FirstOrDefaultAsync(e => e.Id == envioId);
        if (envio == null || envio.ClienteId != clienteId)
            return Resultado<SeguimientoEnvio>.Falla(MensajeNoPuedesVerSeguimiento);

        var estado = envio.Estado.ToString();

        if (!EstaEnCurso(envio.Estado))
            return Resultado<SeguimientoEnvio>.Ok(new SeguimientoEnvio(envio.Id, estado, false, null, null, null, null, null, null));

        var recogida = new PuntoSeguimiento(envio.OrigenLatitud, envio.OrigenLongitud);
        var entrega = new PuntoSeguimiento(envio.DestinoLatitud, envio.DestinoLongitud);

        if (envio.UbicacionLatitud == null || envio.UbicacionLongitud == null || envio.UbicacionActualizadaEnUtc == null)
            return Resultado<SeguimientoEnvio>.Ok(new SeguimientoEnvio(envio.Id, estado, true, recogida, entrega, null, null, null, null));

        var ubicacion = new PuntoSeguimiento(envio.UbicacionLatitud.Value, envio.UbicacionLongitud.Value);
        var objetivo = envio.Estado == EstadoEnvio.Asignado ? recogida : entrega;
        var distancia = TarifaEnvio.CalcularDistanciaKm(ubicacion.Latitud, ubicacion.Longitud, objetivo.Latitud, objetivo.Longitud);
        var segundos = Math.Max(0, (int)(_reloj.AhoraUtc - envio.UbicacionActualizadaEnUtc.Value).TotalSeconds);

        return Resultado<SeguimientoEnvio>.Ok(new SeguimientoEnvio(
            envio.Id,
            estado,
            true,
            recogida,
            entrega,
            ubicacion,
            segundos,
            distancia,
            EstimadorViaje.Minutos(distancia)));
    }

    private static bool EstaEnCurso(EstadoEnvio estado) => estado == EstadoEnvio.Asignado || estado == EstadoEnvio.EnRuta;

    private static bool CoordenadasValidas(double? latitud, double? longitud) =>
        latitud.HasValue && longitud.HasValue
        && double.IsFinite(latitud.Value) && double.IsFinite(longitud.Value)
        && latitud.Value >= -90 && latitud.Value <= 90
        && longitud.Value >= -180 && longitud.Value <= 180;
}
