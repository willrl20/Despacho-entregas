using System.Text;
using System.Text.Json;
using Despacho.Core.Comun;
using Despacho.Negocio.Envios;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Navegacion;

public sealed class PlanificadorOpenRouteService : IPlanificadorRutas
{
    private readonly HttpClient _http;
    private readonly OpcionesOpenRouteService _opciones;
    private readonly ILogger _logger;

    public const string MensajeNoConfigurado = "La navegación no está configurada.";
    public const string MensajeNoDisponible = "No pudimos calcular la ruta. Intenta más tarde.";
    public const string MensajeSinRuta = "No encontramos una ruta por calle hasta ese punto.";

    private const string Url = "https://api.openrouteservice.org/v2/directions/driving-car/geojson";

    public PlanificadorOpenRouteService(HttpClient http, OpcionesOpenRouteService opciones, ILogger<PlanificadorOpenRouteService>? logger = null)
    {
        _http = http;
        _opciones = opciones;
        _logger = logger ?? NullLogger<PlanificadorOpenRouteService>.Instance;
    }

    public async Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino)
    {
        if (string.IsNullOrWhiteSpace(_opciones.ClaveApi))
            return Resultado<RutaNavegacion>.Falla(MensajeNoConfigurado);

        // OpenRouteService recibe cada punto como [longitud, latitud].
        var cuerpo = JsonSerializer.Serialize(new
        {
            coordinates = new[]
            {
                new[] { longitudOrigen, latitudOrigen },
                new[] { longitudDestino, latitudDestino }
            },
            language = "es",
            instructions = true,
            units = "m"
        });

        string respuesta;
        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Post, Url)
            {
                Content = new StringContent(cuerpo, Encoding.UTF8, "application/json")
            };
            peticion.Headers.TryAddWithoutValidation("Authorization", _opciones.ClaveApi);

            using var resultado = await _http.SendAsync(peticion);
            if ((int)resultado.StatusCode == 404)
                return Resultado<RutaNavegacion>.Falla(MensajeSinRuta);
            if (!resultado.IsSuccessStatusCode)
            {
                // 401/403: la clave no es válida; 429: se acabó la cuota del día o del minuto.
                _logger.LogWarning("OpenRouteService respondió {Estado} al calcular una ruta.", (int)resultado.StatusCode);
                return Resultado<RutaNavegacion>.Falla(MensajeNoDisponible);
            }

            respuesta = await resultado.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("No se pudo contactar a OpenRouteService: {Tipo}.", ex.GetType().Name);
            return Resultado<RutaNavegacion>.Falla(MensajeNoDisponible);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("OpenRouteService tardó demasiado en responder.");
            return Resultado<RutaNavegacion>.Falla(MensajeNoDisponible);
        }

        try
        {
            using var documento = JsonDocument.Parse(respuesta);
            var ruta = LeerRuta(documento.RootElement);
            return ruta is null
                ? Resultado<RutaNavegacion>.Falla(MensajeNoDisponible)
                : Resultado<RutaNavegacion>.Ok(ruta);
        }
        catch (JsonException)
        {
            return Resultado<RutaNavegacion>.Falla(MensajeNoDisponible);
        }
    }

    private static RutaNavegacion? LeerRuta(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("features", out var rutas) || rutas.ValueKind != JsonValueKind.Array || rutas.GetArrayLength() == 0)
            return null;

        var ruta = rutas[0];
        if (!ruta.TryGetProperty("geometry", out var geometria)
            || !geometria.TryGetProperty("coordinates", out var coordenadas)
            || coordenadas.ValueKind != JsonValueKind.Array)
            return null;

        var trazado = new List<PuntoSeguimiento>();
        foreach (var coordenada in coordenadas.EnumerateArray())
        {
            if (coordenada.ValueKind != JsonValueKind.Array || coordenada.GetArrayLength() < 2
                || coordenada[0].ValueKind != JsonValueKind.Number || coordenada[1].ValueKind != JsonValueKind.Number)
                return null;
            trazado.Add(new PuntoSeguimiento(coordenada[1].GetDouble(), coordenada[0].GetDouble()));
        }

        if (trazado.Count < 2)
            return null;

        if (!ruta.TryGetProperty("properties", out var propiedades)
            || !propiedades.TryGetProperty("segments", out var segmentos)
            || segmentos.ValueKind != JsonValueKind.Array)
            return null;

        var pasos = new List<PasoNavegacion>();
        double distanciaTotal = 0;
        double duracionTotal = 0;

        foreach (var segmento in segmentos.EnumerateArray())
        {
            distanciaTotal += LeerNumero(segmento, "distance");
            duracionTotal += LeerNumero(segmento, "duration");

            if (!segmento.TryGetProperty("steps", out var lista) || lista.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var paso in lista.EnumerateArray())
            {
                if (!paso.TryGetProperty("instruction", out var instruccion) || instruccion.ValueKind != JsonValueKind.String)
                    continue;
                if (!paso.TryGetProperty("way_points", out var puntos) || puntos.ValueKind != JsonValueKind.Array
                    || puntos.GetArrayLength() == 0 || puntos[0].ValueKind != JsonValueKind.Number)
                    continue;

                var indice = puntos[0].GetInt32();
                if (indice < 0 || indice >= trazado.Count)
                    continue;

                var punto = trazado[indice];
                var tipo = paso.TryGetProperty("type", out var valorTipo) && valorTipo.ValueKind == JsonValueKind.Number
                    ? valorTipo.GetInt32()
                    : -1;

                pasos.Add(new PasoNavegacion(
                    instruccion.GetString() ?? string.Empty,
                    tipo,
                    LeerNumero(paso, "distance"),
                    LeerNumero(paso, "duration"),
                    punto.Latitud,
                    punto.Longitud));
            }
        }

        if (pasos.Count == 0)
            return null;

        return new RutaNavegacion(distanciaTotal, duracionTotal, trazado, pasos);
    }

    private static double LeerNumero(JsonElement elemento, string propiedad) =>
        elemento.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.Number
            ? valor.GetDouble()
            : 0;
}
