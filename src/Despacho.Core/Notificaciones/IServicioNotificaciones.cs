using Despacho.Core.Comun;

namespace Despacho.Core.Notificaciones;

public interface IServicioNotificaciones
{
    // tipo: qué evento originó la notificación (TiposNotificacion o un tipo propio del negocio).
    Task<Resultado> NotificarAsync(int usuarioId, string titulo, string mensaje, string tipo = TiposNotificacion.General);

    Task<Resultado> NotificarAdministradoresAsync(string titulo, string mensaje, string tipo = TiposNotificacion.General);

    Task<IReadOnlyList<NotificacionResumen>> ListarAsync(int usuarioId, bool soloNoLeidas);

    Task<Resultado> MarcarLeidaAsync(int usuarioId, int notificacionId);

    Task<Resultado> CambiarPreferenciaCorreoAsync(int usuarioId, bool correoActivo);

    Task<bool> CorreoActivoAsync(int usuarioId);
}
