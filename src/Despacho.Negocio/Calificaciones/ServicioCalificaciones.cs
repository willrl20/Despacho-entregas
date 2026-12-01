using Despacho.Core.Comun;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Calificaciones;

// El cliente califica al repartidor una sola vez, cuando el envío ya fue entregado.
public sealed class ServicioCalificaciones : IServicioCalificaciones
{
    public const int EstrellasMinimas = 1;
    public const int EstrellasMaximas = 5;
    public const int LargoMaximoComentario = 300;
    public const int CantidadRecientes = 5;

    public const string MensajeNoEsTuEnvio = "No puedes calificar este envío.";
    public const string MensajeNoEntregado = "Podrás calificar al repartidor cuando el envío esté entregado.";
    public const string MensajeYaCalificado = "Ya calificaste este envío.";
    public const string MensajeEstrellasInvalidas = "Elige de 1 a 5 estrellas.";
    public const string MensajeComentarioLargo = "El comentario no puede pasar de 300 caracteres.";
    public const string MensajeSinPermiso = "Solo los repartidores pueden ver sus calificaciones.";
    public const string TituloNuevaCalificacion = "Te calificaron";

    private readonly NegocioDbContext _db;
    private readonly IServicioPermisos _permisos;
    private readonly IServicioNotificaciones _notificaciones;
    private readonly IReloj _reloj;
    private readonly ILogger _logger;

    public ServicioCalificaciones(
        NegocioDbContext db,
        IServicioPermisos permisos,
        IServicioNotificaciones notificaciones,
        IReloj reloj,
        ILogger<ServicioCalificaciones>? logger = null)
    {
        _db = db;
        _permisos = permisos;
        _notificaciones = notificaciones;
        _reloj = reloj;
        _logger = logger ?? NullLogger<ServicioCalificaciones>.Instance;
    }

    public async Task<Resultado> CalificarAsync(int clienteId, int envioId, int? estrellas, string? comentario)
    {
        if (estrellas is not int valor || valor < EstrellasMinimas || valor > EstrellasMaximas)
            return Resultado.Falla(MensajeEstrellasInvalidas);

        var limpio = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        if (limpio is { Length: > LargoMaximoComentario })
            return Resultado.Falla(MensajeComentarioLargo);

        var envio = await _db.Envios.FindAsync(envioId);
        if (envio == null || envio.ClienteId != clienteId)
            return Resultado.Falla(MensajeNoEsTuEnvio);

        if (envio.Estado != EstadoEnvio.Entregado || envio.RepartidorId is not int repartidorId)
            return Resultado.Falla(MensajeNoEntregado);

        if (envio.Calificacion != null)
            return Resultado.Falla(MensajeYaCalificado);

        envio.Calificacion = valor;
        envio.ComentarioCalificacion = limpio;
        envio.CalificadoEnUtc = _reloj.AhoraUtc;

        // Calificacion es token de concurrencia: si el cliente envía dos veces a la vez, solo se guarda la primera.
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return Resultado.Falla(MensajeYaCalificado);
        }

        var texto = valor == 1 ? "1 estrella" : $"{valor} estrellas";
        await AvisoSeguro.EjecutarAsync(_logger, "EnvioCalificado", repartidorId, () =>
            _notificaciones.NotificarAsync(
                repartidorId,
                TituloNuevaCalificacion,
                $"El cliente del envío #{envio.Id} te dio {texto}.",
                TiposNotificacionEnvio.EnvioCalificado));

        return Resultado.Ok();
    }

    public async Task<Resultado<ResumenCalificaciones>> ResumenDeRepartidorAsync(int repartidorId)
    {
        if (!await _permisos.TienePermisoAsync(repartidorId, Permiso.Repartidor))
            return Resultado<ResumenCalificaciones>.Falla(MensajeSinPermiso);

        var calificados = _db.Envios.AsNoTracking()
            .Where(e => e.RepartidorId == repartidorId && e.Calificacion != null);

        var cantidad = await calificados.CountAsync();
        double? promedio = cantidad == 0
            ? null
            : Math.Round(await calificados.AverageAsync(e => (double)e.Calificacion!.Value), 1);

        var recientes = await calificados
            .OrderByDescending(e => e.CalificadoEnUtc)
            .ThenByDescending(e => e.Id)
            .Take(CantidadRecientes)
            .Select(e => new CalificacionRecibida(e.Id, e.Calificacion!.Value, e.ComentarioCalificacion, e.CalificadoEnUtc!.Value))
            .ToListAsync();

        return Resultado<ResumenCalificaciones>.Ok(new ResumenCalificaciones(promedio, cantidad, recientes));
    }
}
