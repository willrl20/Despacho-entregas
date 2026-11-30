using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Navegacion;

public sealed class ServicioNavegacion : IServicioNavegacion
{
    private readonly NegocioDbContext _db;
    private readonly IPlanificadorRutas _planificador;

    public const string MensajeNoEsTuEnvio = "No eres el repartidor de este envío.";
    public const string MensajeEstadoNoPermite = "Solo puedes navegar mientras el envío está asignado o en ruta.";
    public const string MensajeCoordenadasInvalidas = "La ubicación no es válida. La latitud va de -90 a 90 y la longitud de -180 a 180.";

    public const string DestinoRecogida = "Recogida";
    public const string DestinoEntrega = "Entrega";

    public ServicioNavegacion(NegocioDbContext db, IPlanificadorRutas planificador)
    {
        _db = db;
        _planificador = planificador;
    }

    public async Task<Resultado<NavegacionEnvio>> CalcularAsync(int repartidorId, int envioId, double? latitud, double? longitud)
    {
        if (!CoordenadasValidas(latitud, longitud))
            return Resultado<NavegacionEnvio>.Falla(MensajeCoordenadasInvalidas);

        var envio = await _db.Envios.AsNoTracking().FirstOrDefaultAsync(e => e.Id == envioId);
        if (envio == null || envio.RepartidorId != repartidorId)
            return Resultado<NavegacionEnvio>.Falla(MensajeNoEsTuEnvio);

        if (envio.Estado != EstadoEnvio.Asignado && envio.Estado != EstadoEnvio.EnRuta)
            return Resultado<NavegacionEnvio>.Falla(MensajeEstadoNoPermite);

        // Antes de recoger, la ruta lleva a la recogida; después, a la entrega.
        var vaARecoger = envio.Estado == EstadoEnvio.Asignado;
        var destino = vaARecoger
            ? new PuntoSeguimiento(envio.OrigenLatitud, envio.OrigenLongitud)
            : new PuntoSeguimiento(envio.DestinoLatitud, envio.DestinoLongitud);

        var ruta = await _planificador.CalcularAsync(latitud!.Value, longitud!.Value, destino.Latitud, destino.Longitud);
        if (!ruta.Exito)
            return Resultado<NavegacionEnvio>.Falla(ruta.Error!);

        return Resultado<NavegacionEnvio>.Ok(new NavegacionEnvio(
            envio.Id,
            envio.Estado.ToString(),
            vaARecoger ? DestinoRecogida : DestinoEntrega,
            destino,
            ruta.Valor!));
    }

    private static bool CoordenadasValidas(double? latitud, double? longitud) =>
        latitud.HasValue && longitud.HasValue
        && double.IsFinite(latitud.Value) && double.IsFinite(longitud.Value)
        && latitud.Value >= -90 && latitud.Value <= 90
        && longitud.Value >= -180 && longitud.Value <= 180;
}
