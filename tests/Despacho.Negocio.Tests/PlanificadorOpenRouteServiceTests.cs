using System.Net;
using System.Text.Json;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Navegacion;

namespace Despacho.Negocio.Tests;

public class PlanificadorOpenRouteServiceTests
{
    private const string ClaveDePrueba = "clave-secreta-de-prueba";

    private const string RespuestaValida = """
        {"type":"FeatureCollection","features":[{
          "geometry":{"type":"LineString","coordinates":[[-69.9312,18.4861],[-69.9300,18.4850],[-69.9200,18.4800],[-69.8923,18.4712]]},
          "properties":{
            "segments":[{"distance":4250.5,"duration":610.2,"steps":[
              {"distance":150.0,"duration":20.0,"type":11,"instruction":"Diríjase al sureste por Calle El Conde","name":"Calle El Conde","way_points":[0,1]},
              {"distance":4100.5,"duration":590.2,"type":1,"instruction":"Gire a la derecha por Avenida George Washington","name":"Avenida George Washington","way_points":[1,3]},
              {"distance":0.0,"duration":0.0,"type":10,"instruction":"Llegada a su destino","name":"-","way_points":[3,3]}
            ]}],
            "summary":{"distance":4250.5,"duration":610.2}
          }
        }]}
        """;

    private sealed class ManejadorFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _estado;
        private readonly string _cuerpo;

        public ManejadorFalso(HttpStatusCode estado, string cuerpo)
        {
            _estado = estado;
            _cuerpo = cuerpo;
        }

        public int Llamadas { get; private set; }
        public HttpMethod? UltimoMetodo { get; private set; }
        public Uri? UltimaUrl { get; private set; }
        public string? UltimaAutorizacion { get; private set; }
        public string? UltimoCuerpo { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Llamadas++;
            UltimoMetodo = request.Method;
            UltimaUrl = request.RequestUri;
            UltimaAutorizacion = request.Headers.TryGetValues("Authorization", out var valores) ? valores.Single() : null;
            UltimoCuerpo = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_estado) { Content = new StringContent(_cuerpo) };
        }
    }

    private sealed class ManejadorQueFalla : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("No se pudo conectar.");
    }

    private sealed class ManejadorQueTarda : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new TaskCanceledException("Se agotó el tiempo.");
    }

    private static PlanificadorOpenRouteService Crear(HttpMessageHandler manejador, string? clave = ClaveDePrueba) =>
        new(new HttpClient(manejador), new OpcionesOpenRouteService { ClaveApi = clave });

    // RF-NAV-01
    [Fact]
    public async Task CalcularAsync_RespuestaValida_LeeElTrazadoYLosPasosConSuPunto()
    {
        // Arrange
        var planificador = Crear(new ManejadorFalso(HttpStatusCode.OK, RespuestaValida));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.True(resultado.Exito);
        var ruta = resultado.Valor!;
        Assert.Equal(4250.5, ruta.DistanciaMetros);
        Assert.Equal(610.2, ruta.DuracionSegundos);
        Assert.Equal(4, ruta.Trazado.Count);
        Assert.Equal(new PuntoSeguimiento(18.4861, -69.9312), ruta.Trazado[0]);
        Assert.Equal(3, ruta.Pasos.Count);
        Assert.Equal(new PasoNavegacion("Gire a la derecha por Avenida George Washington", 1, 4100.5, 590.2, 18.4850, -69.9300), ruta.Pasos[1]);
        Assert.Equal(10, ruta.Pasos[2].Tipo);
        Assert.Equal(18.4712, ruta.Pasos[2].Latitud);
    }

    // RF-NAV-01
    [Fact]
    public async Task CalcularAsync_EnviaLaClaveEnLaCabeceraYLosPuntosComoLongitudLatitudEnEspanol()
    {
        // Arrange
        var manejador = new ManejadorFalso(HttpStatusCode.OK, RespuestaValida);
        var planificador = Crear(manejador);
        // Act
        await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.Equal(HttpMethod.Post, manejador.UltimoMetodo);
        Assert.Equal(ClaveDePrueba, manejador.UltimaAutorizacion);
        Assert.DoesNotContain(ClaveDePrueba, manejador.UltimaUrl!.ToString());
        using var cuerpo = JsonDocument.Parse(manejador.UltimoCuerpo!);
        var coordenadas = cuerpo.RootElement.GetProperty("coordinates");
        Assert.Equal(-69.9312, coordenadas[0][0].GetDouble());
        Assert.Equal(18.4861, coordenadas[0][1].GetDouble());
        Assert.Equal(-69.8923, coordenadas[1][0].GetDouble());
        Assert.Equal(18.4712, coordenadas[1][1].GetDouble());
        Assert.Equal("es", cuerpo.RootElement.GetProperty("language").GetString());
    }

    // RF-NAV-03
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CalcularAsync_SinClave_FallaSinLlamarALaApi(string? clave)
    {
        // Arrange
        var manejador = new ManejadorFalso(HttpStatusCode.OK, RespuestaValida);
        var planificador = Crear(manejador, clave);
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoConfigurado, resultado.Error);
        Assert.Equal(0, manejador.Llamadas);
    }

    // RF-NAV-03
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task CalcularAsync_LaApiRespondeError_DevuelveNoDisponible(HttpStatusCode estado)
    {
        // Arrange
        var planificador = Crear(new ManejadorFalso(estado, "{\"error\":\"algo\"}"));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-03
    [Fact]
    public async Task CalcularAsync_NoHayRutaPorCalle_DevuelveSinRuta()
    {
        // Arrange
        var planificador = Crear(new ManejadorFalso(HttpStatusCode.NotFound, "{\"error\":{\"code\":2010}}"));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.0, -68.0);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeSinRuta, resultado.Error);
    }

    // RF-NAV-03
    [Fact]
    public async Task CalcularAsync_NoSePuedeConectar_DevuelveNoDisponible()
    {
        // Arrange
        var planificador = Crear(new ManejadorQueFalla());
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-03
    [Fact]
    public async Task CalcularAsync_SeAgotaElTiempo_DevuelveNoDisponible()
    {
        // Arrange
        var planificador = Crear(new ManejadorQueTarda());
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-03
    [Theory]
    [InlineData("no es json")]
    [InlineData("{}")]
    [InlineData("{\"features\":[]}")]
    [InlineData("{\"features\":[{\"geometry\":{\"coordinates\":[[-69.93,18.48]]},\"properties\":{\"segments\":[]}}]}")]
    [InlineData("{\"features\":[{\"geometry\":{\"coordinates\":[[-69.93,18.48],[-69.89,18.47]]},\"properties\":{\"segments\":[{\"steps\":[]}]}}]}")]
    [InlineData("{\"features\":[{\"geometry\":{\"coordinates\":[[\"a\",18.48],[-69.89,18.47]]},\"properties\":{\"segments\":[]}}]}")]
    public async Task CalcularAsync_RespuestaIncompleta_DevuelveNoDisponible(string cuerpo)
    {
        // Arrange
        var planificador = Crear(new ManejadorFalso(HttpStatusCode.OK, cuerpo));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }
}
