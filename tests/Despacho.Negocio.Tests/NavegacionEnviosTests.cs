using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Navegacion;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class NavegacionEnviosTests
{
    private const int Repartidor = 10;
    private const int OtroRepartidor = 11;
    private const int Cliente = 30;

    private const double OrigenLat = 18.4861;
    private const double OrigenLng = -69.8571;
    private const double DestinoLat = 18.4700;
    private const double DestinoLng = -69.8900;

    private sealed class PlanificadorFalso : IPlanificadorRutas
    {
        private readonly Resultado<RutaNavegacion> _respuesta;

        public PlanificadorFalso(Resultado<RutaNavegacion> respuesta)
        {
            _respuesta = respuesta;
        }

        public int Llamadas { get; private set; }
        public (double LatOrigen, double LngOrigen, double LatDestino, double LngDestino)? UltimaConsulta { get; private set; }

        public Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino)
        {
            Llamadas++;
            UltimaConsulta = (latitudOrigen, longitudOrigen, latitudDestino, longitudDestino);
            return Task.FromResult(_respuesta);
        }
    }

    private static readonly RutaNavegacion RutaDePrueba = new(
        1200,
        180,
        new[] { new PuntoSeguimiento(18.48, -69.86), new PuntoSeguimiento(18.47, -69.89) },
        new[] { new PasoNavegacion("Gire a la derecha", 1, 1200, 180, 18.48, -69.86) });

    private static DbContextOptions<NegocioDbContext> NuevaBase() =>
        new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    private static async Task<int> CrearEnvioAsync(DbContextOptions<NegocioDbContext> opciones, params EstadoEnvio[] transiciones)
    {
        using var db = new NegocioDbContext(opciones);
        var envio = new Envio
        {
            ClienteId = Cliente,
            ContactoNombre = "Ana Perez",
            ContactoTelefono = "809-555-1234",
            DescripcionPaquete = "Documentos",
            OrigenLatitud = OrigenLat,
            OrigenLongitud = OrigenLng,
            DestinoLatitud = DestinoLat,
            DestinoLongitud = DestinoLng,
            CreadoEnUtc = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc)
        };
        foreach (var estado in transiciones)
        {
            envio.CambiarEstado(estado);
            if (estado == EstadoEnvio.Asignado)
                envio.RepartidorId = Repartidor;
        }
        db.Envios.Add(envio);
        await db.SaveChangesAsync();
        return envio.Id;
    }

    // RF-NAV-01
    [Fact]
    public async Task CalcularAsync_EnvioAsignado_CalculaLaRutaDesdeElRepartidorHastaLaRecogida()
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, EstadoEnvio.Asignado);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, id, 18.50, -69.95);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(ServicioNavegacion.DestinoRecogida, resultado.Valor!.Destino);
        Assert.Equal(new PuntoSeguimiento(OrigenLat, OrigenLng), resultado.Valor.PuntoDestino);
        Assert.Equal((18.50, -69.95, OrigenLat, OrigenLng), planificador.UltimaConsulta!.Value);
        Assert.Same(RutaDePrueba, resultado.Valor.Ruta);
    }

    // RF-NAV-01
    [Fact]
    public async Task CalcularAsync_EnvioEnRuta_CalculaLaRutaHastaLaEntrega()
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, EstadoEnvio.Asignado, EstadoEnvio.EnRuta);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(ServicioNavegacion.DestinoEntrega, resultado.Valor!.Destino);
        Assert.Equal((18.48, -69.86, DestinoLat, DestinoLng), planificador.UltimaConsulta!.Value);
    }

    // RF-NAV-02
    [Fact]
    public async Task CalcularAsync_OtroRepartidor_FallaSinLlamarALaApi()
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, EstadoEnvio.Asignado);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(OtroRepartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioNavegacion.MensajeNoEsTuEnvio, resultado.Error);
        Assert.Equal(0, planificador.Llamadas);
    }

    // RF-NAV-02
    [Fact]
    public async Task CalcularAsync_EnvioQueNoExiste_Falla()
    {
        // Arrange
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(NuevaBase()), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, 999, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioNavegacion.MensajeNoEsTuEnvio, resultado.Error);
        Assert.Equal(0, planificador.Llamadas);
    }

    // RF-NAV-02
    [Theory]
    [InlineData(new[] { EstadoEnvio.Asignado, EstadoEnvio.EnRuta, EstadoEnvio.Entregado })]
    [InlineData(new[] { EstadoEnvio.Asignado, EstadoEnvio.Cancelado })]
    public async Task CalcularAsync_EnvioTerminado_FallaSinLlamarALaApi(EstadoEnvio[] transiciones)
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, transiciones);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioNavegacion.MensajeEstadoNoPermite, resultado.Error);
        Assert.Equal(0, planificador.Llamadas);
    }

    // RF-NAV-02
    [Theory]
    [InlineData(null, -69.86)]
    [InlineData(18.48, null)]
    [InlineData(91.0, -69.86)]
    [InlineData(18.48, -181.0)]
    [InlineData(double.NaN, -69.86)]
    public async Task CalcularAsync_UbicacionInvalida_FallaSinLlamarALaApi(double? latitud, double? longitud)
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, EstadoEnvio.Asignado);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Ok(RutaDePrueba));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, id, latitud, longitud);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioNavegacion.MensajeCoordenadasInvalidas, resultado.Error);
        Assert.Equal(0, planificador.Llamadas);
    }

    // RF-NAV-03
    [Fact]
    public async Task CalcularAsync_LaApiFalla_DevuelveElMensajeDeLaApi()
    {
        // Arrange
        var opciones = NuevaBase();
        var id = await CrearEnvioAsync(opciones, EstadoEnvio.Asignado);
        var planificador = new PlanificadorFalso(Resultado<RutaNavegacion>.Falla(PlanificadorOpenRouteService.MensajeNoDisponible));
        var servicio = new ServicioNavegacion(new NegocioDbContext(opciones), planificador);
        // Act
        var resultado = await servicio.CalcularAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(PlanificadorOpenRouteService.MensajeNoDisponible, resultado.Error);
    }
}
