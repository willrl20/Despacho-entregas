using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using RedIp = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace Despacho.Api.Seguridad;

// Límites por IP para que nadie pueda saturar la API ni gastar las cuotas de las APIs externas.
public static class LimitesPeticiones
{
    public const string PoliticaCuenta = "cuenta";
    public const string PoliticaApisExternas = "apis-externas";
    public const string MensajeDemasiadas = "Demasiadas solicitudes. Espera un momento e intenta de nuevo.";

    // Toda la API: la página consulta cada 10 segundos, así que 300 por minuto deja mucho margen a una persona.
    public const int LimiteGeneral = 300;
    public static readonly TimeSpan VentanaGeneral = TimeSpan.FromMinutes(1);

    // Iniciar sesión, registrarse, activar y recuperar contraseña: frena a quien prueba cuenta tras cuenta.
    public const int LimiteCuenta = 20;
    public static readonly TimeSpan VentanaCuenta = TimeSpan.FromMinutes(10);

    // Buscar direcciones y calcular rutas gastan la cuota gratis de OpenCage y OpenRouteService.
    public const int LimiteApisExternas = 30;
    public static readonly TimeSpan VentanaApisExternas = TimeSpan.FromMinutes(1);

    // Solo se cree la cabecera X-Forwarded-For si la petición llega desde la propia máquina o una red privada
    // (el proxy de Vite, Docker o el túnel). Desde internet, esa cabecera se ignora y no sirve para esquivar el límite.
    private static readonly RedIp[] RedesDeConfianza =
    {
        new(IPAddress.Parse("127.0.0.0"), 8),
        new(IPAddress.Parse("10.0.0.0"), 8),
        new(IPAddress.Parse("172.16.0.0"), 12),
        new(IPAddress.Parse("192.168.0.0"), 16),
        new(IPAddress.IPv6Loopback, 128),
    };

    public static string ClaveCliente(HttpContext http)
    {
        var ip = http.Connection.RemoteIpAddress;
        if (ip is null)
            return "desconocido";
        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
    }

    public static RateLimitPartition<string> General(HttpContext http) =>
        Ventana(ClaveCliente(http), LimiteGeneral, VentanaGeneral);

    public static RateLimitPartition<string> Cuenta(HttpContext http) =>
        Ventana(ClaveCliente(http), LimiteCuenta, VentanaCuenta);

    public static RateLimitPartition<string> ApisExternas(HttpContext http) =>
        Ventana(ClaveCliente(http), LimiteApisExternas, VentanaApisExternas);

    private static RateLimitPartition<string> Ventana(string clave, int limite, TimeSpan ventana) =>
        RateLimitPartition.GetFixedWindowLimiter(clave, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limite,
            Window = ventana,
            QueueLimit = 0,
            AutoReplenishment = true
        });

    public static void Configurar(RateLimiterOptions opciones)
    {
        opciones.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(General);
        opciones.AddPolicy(PoliticaCuenta, Cuenta);
        opciones.AddPolicy(PoliticaApisExternas, ApisExternas);
        opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        opciones.OnRejected = AlRechazarAsync;
    }

    public static async ValueTask AlRechazarAsync(OnRejectedContext contexto, CancellationToken cancelacion)
    {
        var respuesta = contexto.HttpContext.Response;
        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
            respuesta.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        respuesta.StatusCode = StatusCodes.Status429TooManyRequests;
        await respuesta.WriteAsJsonAsync(new { error = MensajeDemasiadas }, cancelacion);
    }

    public static void ConfigurarProxies(ForwardedHeadersOptions opciones)
    {
        opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
        opciones.ForwardLimit = 3;
        opciones.KnownProxies.Clear();
        opciones.KnownNetworks.Clear();
        foreach (var red in RedesDeConfianza)
            opciones.KnownNetworks.Add(red);
    }
}
