using System.Globalization;
using System.Net;
using Despacho.Core.Comun;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Navegacion;

namespace Despacho.Negocio.Tests;

public class PlanificadorOsrmTests
{
    private const string RespuestaValida = """
        {"code":"Ok","routes":[{
          "distance":4250.5,"duration":610.2,
          "geometry":{"type":"LineString","coordinates":[[-69.9312,18.4861],[-69.9300,18.4850],[-69.9200,18.4800],[-69.8923,18.4712]]},
          "legs":[{"steps":[
            {"distance":150.0,"duration":20.0,"name":"Calle El Conde","maneuver":{"type":"depart","location":[-69.9312,18.4861]}},
            {"distance":3000.0,"duration":400.0,"name":"Avenida George Washington","maneuver":{"type":"turn","modifier":"right","location":[-69.9300,18.4850]}},
            {"distance":1100.5,"duration":190.2,"name":"","maneuver":{"type":"roundabout","modifier":"right","exit":2,"location":[-69.9200,18.4800]}},
            {"distance":0.0,"duration":0.0,"name":"","maneuver":{"type":"arrive","location":[-69.8923,18.4712]}}
          ]}]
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

        public Uri? UltimaUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UltimaUrl = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(_estado) { Content = new StringContent(_cuerpo) });
        }
    }

    private sealed class ManejadorQueFalla : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("No se pudo conectar.");
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_RespuestaValida_LeeTrazadoYPasosEnEspanol()
    {
        // Arrange
        var planificador = new PlanificadorOsrm(new HttpClient(new ManejadorFalso(HttpStatusCode.OK, RespuestaValida)));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.True(resultado.Exito);
        var ruta = resultado.Valor!;
        Assert.Equal(4250.5, ruta.DistanciaMetros);
        Assert.Equal(610.2, ruta.DuracionSegundos);
        Assert.Equal(4, ruta.Trazado.Count);
        Assert.Equal(new PuntoSeguimiento(18.4861, -69.9312), ruta.Trazado[0]);
        Assert.Equal(4, ruta.Pasos.Count);
        Assert.Equal(PlanificadorOsrm.TipoSalida, ruta.Pasos[0].Tipo);
        Assert.Equal(PlanificadorOsrm.TipoDerecha, ruta.Pasos[1].Tipo);
        Assert.Equal("Gira a la derecha hacia Avenida George Washington", ruta.Pasos[1].Instruccion);
        Assert.Equal(18.4850, ruta.Pasos[1].Latitud);
        Assert.Equal(PlanificadorOsrm.TipoEntrarRotonda, ruta.Pasos[2].Tipo);
        Assert.Equal("En la rotonda, toma la segunda salida", ruta.Pasos[2].Instruccion);
        Assert.Equal(PlanificadorOsrm.TipoLlegada, ruta.Pasos[3].Tipo);
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_EnviaLongitudLatitudConPuntoDecimalAunqueLaCulturaUseComa()
    {
        // Arrange
        var anterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-DO");
        var manejador = new ManejadorFalso(HttpStatusCode.OK, RespuestaValida);
        try
        {
            // Act
            await new PlanificadorOsrm(new HttpClient(manejador)).CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
        // Assert
        Assert.NotNull(manejador.UltimaUrl);
        Assert.StartsWith(PlanificadorOsrm.UrlBase + "-69.9312,18.4861;-69.8923,18.4712?", manejador.UltimaUrl!.ToString());
        Assert.Contains("steps=true", manejador.UltimaUrl.ToString());
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_SinRutaPorCalle_DevuelveMensajeSinRuta()
    {
        // Arrange
        var planificador = new PlanificadorOsrm(new HttpClient(new ManejadorFalso(HttpStatusCode.BadRequest, """{"code":"NoRoute","message":"Impossible route"}""")));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeSinRuta, resultado.Error);
    }

    // RF-NAV-05
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "error")]
    [InlineData(HttpStatusCode.OK, "esto no es json")]
    [InlineData(HttpStatusCode.OK, """{"code":"Ok","routes":[]}""")]
    public async Task CalcularAsync_RespuestaInvalida_DevuelveNoDisponible(HttpStatusCode estado, string cuerpo)
    {
        // Arrange
        var planificador = new PlanificadorOsrm(new HttpClient(new ManejadorFalso(estado, cuerpo)));
        // Act
        var resultado = await planificador.CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_SinConexion_DevuelveNoDisponible()
    {
        // Act
        var resultado = await new PlanificadorOsrm(new HttpClient(new ManejadorQueFalla())).CalcularAsync(18.4861, -69.9312, 18.4712, -69.8923);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-05
    [Theory]
    [InlineData("turn", "left", "Calle 8", 0, "Gira a la izquierda hacia Calle 8")]
    [InlineData("turn", "slight right", "", 5, "Gira levemente a la derecha")]
    [InlineData("turn", "uturn", "", 9, "Da la vuelta en U")]
    [InlineData("new name", "straight", "Avenida Duarte", 6, "Continúa por Avenida Duarte")]
    [InlineData("fork", "slight left", "Autopista", 12, "Mantente a la izquierda hacia Autopista")]
    [InlineData("end of road", "right", "", 1, "Gira a la derecha")]
    public void Traducir_ManiobrasComunes_DevuelveTipoYFraseEnEspanol(string tipo, string modificador, string calle, int tipoEsperado, string fraseEsperada)
    {
        // Act
        var (tipoObtenido, frase) = PlanificadorOsrm.Traducir(tipo, modificador, null, calle);
        // Assert
        Assert.Equal(tipoEsperado, tipoObtenido);
        Assert.Equal(fraseEsperada, frase);
    }
}

public class PlanificadorConRespaldoTests
{
    private static readonly RutaNavegacion Ruta = new(
        1200,
        180,
        new[] { new PuntoSeguimiento(18.48, -69.86), new PuntoSeguimiento(18.47, -69.89) },
        new[] { new PasoNavegacion("Gira a la derecha", 1, 1200, 180, 18.48, -69.86) });

    private sealed class PlanificadorFalso : IPlanificadorRutas
    {
        private readonly Resultado<RutaNavegacion> _respuesta;

        public PlanificadorFalso(Resultado<RutaNavegacion> respuesta)
        {
            _respuesta = respuesta;
        }

        public int Llamadas { get; private set; }

        public Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino)
        {
            Llamadas++;
            return Task.FromResult(_respuesta);
        }
    }

    private static PlanificadorFalso Ok() => new(Resultado<RutaNavegacion>.Ok(Ruta));
    private static PlanificadorFalso Falla(string mensaje) => new(Resultado<RutaNavegacion>.Falla(mensaje));

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_PrincipalResponde_NoUsaElRespaldo()
    {
        // Arrange
        var principal = Ok();
        var respaldo = Ok();
        // Act
        var resultado = await new PlanificadorConRespaldo(principal, respaldo).CalcularAsync(1, 2, 3, 4);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(1, principal.Llamadas);
        Assert.Equal(0, respaldo.Llamadas);
    }

    // RF-NAV-05
    [Theory]
    [InlineData(PlanificadorOpenRouteService.MensajeNoDisponible)]
    [InlineData(PlanificadorOpenRouteService.MensajeNoConfigurado)]
    public async Task CalcularAsync_PrincipalFalla_UsaLaRutaDelRespaldo(string error)
    {
        // Arrange
        var respaldo = Ok();
        // Act
        var resultado = await new PlanificadorConRespaldo(Falla(error), respaldo).CalcularAsync(1, 2, 3, 4);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Same(Ruta, resultado.Valor);
        Assert.Equal(1, respaldo.Llamadas);
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_AmbosFallan_DevuelveNoDisponible()
    {
        // Act
        var resultado = await new PlanificadorConRespaldo(
            Falla(PlanificadorOpenRouteService.MensajeNoConfigurado),
            Falla(PlanificadorOpenRouteService.MensajeNoDisponible)).CalcularAsync(1, 2, 3, 4);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }

    // RF-NAV-05
    [Fact]
    public async Task CalcularAsync_NingunoEncuentraCalle_DevuelveSinRuta()
    {
        // Act
        var resultado = await new PlanificadorConRespaldo(
            Falla(PlanificadorOpenRouteService.MensajeNoDisponible),
            Falla(PlanificadorOpenRouteService.MensajeSinRuta)).CalcularAsync(1, 2, 3, 4);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeSinRuta, resultado.Error);
    }
}
