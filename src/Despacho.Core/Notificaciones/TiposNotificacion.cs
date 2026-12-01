namespace Despacho.Core.Notificaciones;

// Tipos de notificación del Core. El módulo de negocio define los suyos (por ejemplo, EnvioAceptado)
// sin que el Core tenga que conocerlos: el tipo se guarda como texto.
public static class TiposNotificacion
{
    public const int LargoMaximo = 50;

    public const string General = "General";
    public const string SolicitudCreada = "SolicitudCreada";
    public const string SolicitudAprobada = "SolicitudAprobada";
    public const string SolicitudRechazada = "SolicitudRechazada";
}
