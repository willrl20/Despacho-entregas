using System.Globalization;
using System.Text.Json;
using Despacho.Core.Comun;
using Despacho.Negocio.Envios;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Navegacion;

// Servicio de rutas de respaldo: el servidor público de OSRM (no necesita clave).
// Devuelve la ruta con los mismos tipos de maniobra que OpenRouteService para que el frontend no cambie.
public sealed class PlanificadorOsrm : IPlanificadorRutas
{
    public const string UrlBase = "https://router.project-osrm.org/route/v1/driving/";

    // Tipos de maniobra de OpenRouteService (los que entiende el frontend).
    public const int TipoIzquierda = 0;
    public const int TipoDerecha = 1;
    public const int TipoCerradaIzquierda = 2;
    public const int TipoCerradaDerecha = 3;
    public const int TipoLeveIzquierda = 4;
    public const int TipoLeveDerecha = 5;
    public const int TipoRecto = 6;
    public const int TipoEntrarRotonda = 7;
    public const int TipoSalirRotonda = 8;
    public const int TipoVuelta = 9;
    public const int TipoLlegada = 10;
    public const int TipoSalida = 11;
    public const int TipoMantenerIzquierda = 12;
    public const int TipoMantenerDerecha = 13;

    private static readonly string[] Ordinales = { "primera", "segunda", "tercera", "cuarta", "quinta", "sexta" };

    private readonly HttpClient _http;
    private readonly ILogger _logger;

    public PlanificadorOsrm(HttpClient http, ILogger<PlanificadorOsrm>? logger = null)
    {
        _http = http;
        _logger = logger ?? NullLogger<PlanificadorOsrm>.Instance;
    }

    public async Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino)
    {
        // OSRM recibe cada punto como longitud,latitud y siempre con punto decimal.
        var url = UrlBase
            + Coordenada(longitudOrigen, latitudOrigen) + ";" + Coordenada(longitudDestino, latitudDestino)
            + "?overview=full&geometries=geojson&steps=true";

        string respuesta;
        try
        {
            using var resultado = await _http.GetAsync(url);
            respuesta = await resultado.Content.ReadAsStringAsync();
            if (!resultado.IsSuccessStatusCode && !EsSinRuta(respuesta))
            {
                _logger.LogWarning("OSRM respondió {Estado} al calcular una ruta.", (int)resultado.StatusCode);
                return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning("No se pudo contactar a OSRM: {Tipo}.", ex.GetType().Name);
            return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible);
        }

        try
        {
            using var documento = JsonDocument.Parse(respuesta);
            var raiz = documento.RootElement;
            if (EsSinRuta(raiz))
                return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeSinRuta);

            var ruta = LeerRuta(raiz);
            return ruta is null
                ? Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible)
                : Resultado<RutaNavegacion>.Ok(ruta);
        }
        catch (JsonException)
        {
            return Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible);
        }
    }

    private static string Coordenada(double longitud, double latitud) =>
        longitud.ToString("0.######", CultureInfo.InvariantCulture) + "," + latitud.ToString("0.######", CultureInfo.InvariantCulture);

    private static bool EsSinRuta(string json)
    {
        try
        {
            using var documento = JsonDocument.Parse(json);
            return EsSinRuta(documento.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool EsSinRuta(JsonElement raiz) =>
        raiz.ValueKind == JsonValueKind.Object
        && raiz.TryGetProperty("code", out var codigo)
        && codigo.ValueKind == JsonValueKind.String
        && codigo.GetString() is "NoRoute" or "NoSegment";

    private static RutaNavegacion? LeerRuta(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("routes", out var rutas) || rutas.ValueKind != JsonValueKind.Array || rutas.GetArrayLength() == 0)
            return null;

        var ruta = rutas[0];
        if (!ruta.TryGetProperty("geometry", out var geometria)
            || !geometria.TryGetProperty("coordinates", out var coordenadas)
            || coordenadas.ValueKind != JsonValueKind.Array)
            return null;

        var trazado = new List<PuntoSeguimiento>();
        foreach (var coordenada in coordenadas.EnumerateArray())
        {
            if (!LeerPunto(coordenada, out var punto))
                return null;
            trazado.Add(punto);
        }

        if (trazado.Count < 2 || !ruta.TryGetProperty("legs", out var tramos) || tramos.ValueKind != JsonValueKind.Array)
            return null;

        var pasos = new List<PasoNavegacion>();
        foreach (var tramo in tramos.EnumerateArray())
        {
            if (!tramo.TryGetProperty("steps", out var lista) || lista.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var paso in lista.EnumerateArray())
            {
                if (!paso.TryGetProperty("maneuver", out var maniobra)
                    || !maniobra.TryGetProperty("location", out var ubicacion)
                    || !LeerPunto(ubicacion, out var punto))
                    continue;

                var tipoOsrm = LeerTexto(maniobra, "type");
                var modificador = LeerTexto(maniobra, "modifier");
                var salida = maniobra.TryGetProperty("exit", out var valorSalida) && valorSalida.ValueKind == JsonValueKind.Number
                    ? valorSalida.GetInt32()
                    : (int?)null;
                var calle = LeerTexto(paso, "name");

                var (tipo, instruccion) = Traducir(tipoOsrm, modificador, salida, calle);
                pasos.Add(new PasoNavegacion(
                    instruccion,
                    tipo,
                    LeerNumero(paso, "distance"),
                    LeerNumero(paso, "duration"),
                    punto.Latitud,
                    punto.Longitud));
            }
        }

        if (pasos.Count == 0)
            return null;

        return new RutaNavegacion(LeerNumero(ruta, "distance"), LeerNumero(ruta, "duration"), trazado, pasos);
    }

    // Convierte la maniobra de OSRM al tipo de OpenRouteService y a una frase en español.
    public static (int Tipo, string Instruccion) Traducir(string tipoOsrm, string modificador, int? salida, string calle)
    {
        var hacia = string.IsNullOrWhiteSpace(calle) ? string.Empty : $" hacia {calle.Trim()}";
        var por = string.IsNullOrWhiteSpace(calle) ? string.Empty : $" por {calle.Trim()}";

        switch (tipoOsrm)
        {
            case "depart":
                return (TipoSalida, string.IsNullOrWhiteSpace(calle) ? "Comienza el recorrido" : $"Sal por {calle.Trim()}");
            case "arrive":
                return (TipoLlegada, "Llegaste a tu destino");
            case "roundabout":
            case "rotary":
            case "roundabout turn":
                var ordinal = salida is >= 1 and <= 6 ? $"la {Ordinales[salida.Value - 1]} salida" : salida is > 6 ? $"la salida {salida}" : "la salida";
                return (TipoEntrarRotonda, $"En la rotonda, toma {ordinal}{hacia}");
            case "exit roundabout":
            case "exit rotary":
                return (TipoSalirRotonda, $"Sal de la rotonda{hacia}");
            case "fork":
            case "on ramp":
            case "off ramp":
                if (modificador.Contains("left"))
                    return (TipoMantenerIzquierda, $"Mantente a la izquierda{hacia}");
                if (modificador.Contains("right"))
                    return (TipoMantenerDerecha, $"Mantente a la derecha{hacia}");
                return (TipoRecto, $"Sigue recto{por}");
        }

        return modificador switch
        {
            "left" => (TipoIzquierda, $"Gira a la izquierda{hacia}"),
            "right" => (TipoDerecha, $"Gira a la derecha{hacia}"),
            "sharp left" => (TipoCerradaIzquierda, $"Gira bruscamente a la izquierda{hacia}"),
            "sharp right" => (TipoCerradaDerecha, $"Gira bruscamente a la derecha{hacia}"),
            "slight left" => (TipoLeveIzquierda, $"Gira levemente a la izquierda{hacia}"),
            "slight right" => (TipoLeveDerecha, $"Gira levemente a la derecha{hacia}"),
            "uturn" => (TipoVuelta, $"Da la vuelta en U{hacia}"),
            _ => (TipoRecto, string.IsNullOrEmpty(por) ? "Sigue recto" : $"Continúa{por}"),
        };
    }

    private static bool LeerPunto(JsonElement coordenada, out PuntoSeguimiento punto)
    {
        punto = new PuntoSeguimiento(0, 0);
        if (coordenada.ValueKind != JsonValueKind.Array || coordenada.GetArrayLength() < 2
            || coordenada[0].ValueKind != JsonValueKind.Number || coordenada[1].ValueKind != JsonValueKind.Number)
            return false;
        punto = new PuntoSeguimiento(coordenada[1].GetDouble(), coordenada[0].GetDouble());
        return true;
    }

    private static string LeerTexto(JsonElement elemento, string propiedad) =>
        elemento.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.String
            ? valor.GetString() ?? string.Empty
            : string.Empty;

    private static double LeerNumero(JsonElement elemento, string propiedad) =>
        elemento.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.Number
            ? valor.GetDouble()
            : 0;
}
