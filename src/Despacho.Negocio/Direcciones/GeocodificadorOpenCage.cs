using System.Globalization;
using System.Text.Json;
using Despacho.Core.Comun;

namespace Despacho.Negocio.Direcciones;

public sealed class GeocodificadorOpenCage : IGeocodificador
{
    private readonly HttpClient _http;
    private readonly OpcionesOpenCage _opciones;

    public const string MensajeNoConfigurado = "El servicio de direcciones no está configurado.";
    public const string MensajeNoDisponible = "El servicio de direcciones no está disponible. Intenta más tarde.";
    public const int MaximoLugares = 5;

    private const string UrlBase = "https://api.opencagedata.com/geocode/v1/json";
    private const string RestringirARepublicaDominicana = "&countrycode=do";

    public GeocodificadorOpenCage(HttpClient http, OpcionesOpenCage opciones)
    {
        _http = http;
        _opciones = opciones;
    }

    public async Task<Resultado<string>> ObtenerDireccionAsync(double latitud, double longitud)
    {
        var lat = latitud.ToString(CultureInfo.InvariantCulture);
        var lng = longitud.ToString(CultureInfo.InvariantCulture);

        var cuerpo = await PedirAsync($"{lat}+{lng}", string.Empty, 1);
        if (!cuerpo.Exito)
            return Resultado<string>.Falla(cuerpo.Error!);

        try
        {
            using var documento = JsonDocument.Parse(cuerpo.Valor!);

            if (!documento.RootElement.TryGetProperty("results", out var resultados)
                || resultados.ValueKind != JsonValueKind.Array
                || resultados.GetArrayLength() == 0)
                return Resultado<string>.Falla(MensajeNoDisponible);

            if (!resultados[0].TryGetProperty("formatted", out var formateada)
                || formateada.ValueKind != JsonValueKind.String)
                return Resultado<string>.Falla(MensajeNoDisponible);

            var direccion = formateada.GetString();
            if (string.IsNullOrWhiteSpace(direccion))
                return Resultado<string>.Falla(MensajeNoDisponible);

            return Resultado<string>.Ok(direccion);
        }
        catch (JsonException)
        {
            return Resultado<string>.Falla(MensajeNoDisponible);
        }
    }

    public async Task<Resultado<IReadOnlyList<LugarEncontrado>>> BuscarAsync(string texto)
    {
        var cuerpo = await PedirAsync(Uri.EscapeDataString(texto.Trim()), RestringirARepublicaDominicana, MaximoLugares);
        if (!cuerpo.Exito)
            return Resultado<IReadOnlyList<LugarEncontrado>>.Falla(cuerpo.Error!);

        try
        {
            using var documento = JsonDocument.Parse(cuerpo.Valor!);
            var lugares = new List<LugarEncontrado>();

            if (documento.RootElement.TryGetProperty("results", out var resultados)
                && resultados.ValueKind == JsonValueKind.Array)
            {
                foreach (var resultado in resultados.EnumerateArray())
                {
                    if (lugares.Count >= MaximoLugares)
                        break;

                    var lugar = LeerLugar(resultado);
                    if (lugar is not null)
                        lugares.Add(lugar);
                }
            }

            return Resultado<IReadOnlyList<LugarEncontrado>>.Ok(lugares);
        }
        catch (JsonException)
        {
            return Resultado<IReadOnlyList<LugarEncontrado>>.Falla(MensajeNoDisponible);
        }
    }

    private static LugarEncontrado? LeerLugar(JsonElement resultado)
    {
        if (!resultado.TryGetProperty("formatted", out var formateada) || formateada.ValueKind != JsonValueKind.String)
            return null;

        if (!resultado.TryGetProperty("geometry", out var geometria) || geometria.ValueKind != JsonValueKind.Object)
            return null;

        if (!geometria.TryGetProperty("lat", out var lat) || lat.ValueKind != JsonValueKind.Number
            || !geometria.TryGetProperty("lng", out var lng) || lng.ValueKind != JsonValueKind.Number)
            return null;

        var direccion = formateada.GetString();
        if (string.IsNullOrWhiteSpace(direccion))
            return null;

        return new LugarEncontrado(direccion, lat.GetDouble(), lng.GetDouble());
    }

    private async Task<Resultado<string>> PedirAsync(string consulta, string parametrosExtra, int limite)
    {
        if (string.IsNullOrWhiteSpace(_opciones.ClaveApi))
            return Resultado<string>.Falla(MensajeNoConfigurado);

        var clave = Uri.EscapeDataString(_opciones.ClaveApi);
        var url = $"{UrlBase}?q={consulta}&key={clave}&language=es&no_annotations=1&limit={limite}{parametrosExtra}";

        try
        {
            using var respuesta = await _http.GetAsync(url);
            if (!respuesta.IsSuccessStatusCode)
                return Resultado<string>.Falla(MensajeNoDisponible);

            return Resultado<string>.Ok(await respuesta.Content.ReadAsStringAsync());
        }
        catch (HttpRequestException)
        {
            return Resultado<string>.Falla(MensajeNoDisponible);
        }
        catch (TaskCanceledException)
        {
            return Resultado<string>.Falla(MensajeNoDisponible);
        }
    }
}
