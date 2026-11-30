using System.Net;
using Despacho.Negocio.Direcciones;

namespace Despacho.Negocio.Tests;

public class GeocodificadorOpenCageBusquedaTests
{
    private const string ClaveDePrueba = "clave-secreta-de-prueba";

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
        public Uri? UltimaUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Llamadas++;
            UltimaUrl = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(_estado) { Content = new StringContent(_cuerpo) });
        }
    }

    private sealed class ManejadorQueFalla : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException($"No se pudo conectar con {request.RequestUri}");
    }

    private static GeocodificadorOpenCage Crear(HttpMessageHandler manejador, string? clave = ClaveDePrueba) =>
        new(new HttpClient(manejador), new OpcionesOpenCage { ClaveApi = clave });

    // RF-NEG-02
    [Fact]
    public async Task BuscarAsync_RespuestaConLugares_PideSoloRepublicaDominicanaEnEspanolYLosLee()
    {
        // Arrange
        var manejador = new ManejadorFalso(HttpStatusCode.OK, """
            {"results":[
              {"formatted":"Torre Gaspar Polanco, Santo Domingo","geometry":{"lat":18.47,"lng":-69.94}},
              {"formatted":"Sin geometria"},
              {"formatted":"Otro lugar","geometry":{"lat":18.5,"lng":-69.9}}
            ]}
            """);
        var geocodificador = Crear(manejador);

        // Act
        var resultado = await geocodificador.BuscarAsync("Torre Gaspar Polanco, Avenida Gaspar Polanco");

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(2, resultado.Valor!.Count);
        Assert.Equal(new LugarEncontrado("Torre Gaspar Polanco, Santo Domingo", 18.47, -69.94), resultado.Valor[0]);
        var consulta = manejador.UltimaUrl!.Query;
        Assert.Contains("countrycode=do", consulta);
        Assert.Contains("language=es", consulta);
        Assert.Contains("limit=5", consulta);
    }

    // RF-NEG-02
    [Fact]
    public async Task BuscarAsync_MasDeCincoResultados_DevuelveSoloCinco()
    {
        // Arrange
        var lugares = string.Join(",", Enumerable.Range(1, 8).Select(i =>
            "{\"formatted\":\"Lugar " + i + "\",\"geometry\":{\"lat\":18." + i + ",\"lng\":-69." + i + "}}"));
        var geocodificador = Crear(new ManejadorFalso(HttpStatusCode.OK, "{\"results\":[" + lugares + "]}"));

        // Act
        var resultado = await geocodificador.BuscarAsync("Avenida Lincoln");

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(5, resultado.Valor!.Count);
    }

    // RD-07
    [Fact]
    public async Task BuscarAsync_SinClave_DevuelveErrorSinLlamarAInternet()
    {
        // Arrange
        var manejador = new ManejadorFalso(HttpStatusCode.OK, "{}");
        var geocodificador = Crear(manejador, clave: null);

        // Act
        var resultado = await geocodificador.BuscarAsync("Avenida Lincoln");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoConfigurado, resultado.Error);
        Assert.Equal(0, manejador.Llamadas);
    }

    // RD-07
    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task BuscarAsync_OpenCageRespondeError_DevuelveErrorControladoSinLaClave(HttpStatusCode estado)
    {
        // Arrange
        var geocodificador = Crear(new ManejadorFalso(estado, "{}"));

        // Act
        var resultado = await geocodificador.BuscarAsync("Avenida Lincoln");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoDisponible, resultado.Error);
        Assert.DoesNotContain(ClaveDePrueba, resultado.Error);
    }

    // RD-07
    [Fact]
    public async Task BuscarAsync_FallaLaConexion_DevuelveErrorControladoSinLaClave()
    {
        // Arrange
        var geocodificador = Crear(new ManejadorQueFalla());

        // Act
        var resultado = await geocodificador.BuscarAsync("Avenida Lincoln");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoDisponible, resultado.Error);
        Assert.DoesNotContain(ClaveDePrueba, resultado.Error);
    }

    // RD-07
    [Fact]
    public async Task BuscarAsync_RespuestaQueNoEsJson_DevuelveErrorControlado()
    {
        // Arrange
        var geocodificador = Crear(new ManejadorFalso(HttpStatusCode.OK, "esto no es json"));

        // Act
        var resultado = await geocodificador.BuscarAsync("Avenida Lincoln");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoDisponible, resultado.Error);
    }
}
