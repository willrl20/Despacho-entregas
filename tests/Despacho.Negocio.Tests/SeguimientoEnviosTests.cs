using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Despacho.Negocio.Tests;

public class SeguimientoEnviosTests
{
    private const int Repartidor = 10;
    private const int OtroRepartidor = 11;
    private const int Cliente = 30;
    private const int OtroCliente = 31;

    private const double OrigenLat = 18.4861;
    private const double OrigenLng = -69.8571;
    private const double DestinoLat = 18.4700;
    private const double DestinoLng = -69.8900;

    private sealed class RelojAjustable : IReloj
    {
        public DateTime AhoraUtc { get; set; } = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    }

    private sealed class InterceptorQueFalla : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            => throw new DbUpdateException("La base no responde.");
    }

    private sealed class Entorno
    {
        private readonly string _nombreBase = Guid.NewGuid().ToString();

        public DbContextOptions<NegocioDbContext> Opciones { get; }

        public Entorno()
        {
            Opciones = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(_nombreBase).Options;
        }

        public RelojAjustable Reloj { get; } = new();

        public ServicioSeguimiento NuevoServicio() => new(new NegocioDbContext(Opciones), Reloj);

        public ServicioSeguimiento NuevoServicioQueFalla()
        {
            var opciones = new DbContextOptionsBuilder<NegocioDbContext>()
                .UseInMemoryDatabase(_nombreBase)
                .AddInterceptors(new InterceptorQueFalla())
                .Options;
            return new ServicioSeguimiento(new NegocioDbContext(opciones), Reloj);
        }

        public async Task<int> CrearEnvioAsync(params EstadoEnvio[] transiciones)
        {
            using var db = new NegocioDbContext(Opciones);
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
                CreadoEnUtc = Reloj.AhoraUtc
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

        public async Task<Envio> LeerAsync(int id)
        {
            using var db = new NegocioDbContext(Opciones);
            return await db.Envios.AsNoTracking().SingleAsync(e => e.Id == id);
        }
    }

    // RF-SEG-01
    [Fact]
    public async Task ActualizarUbicacionAsync_RepartidorAsignado_GuardaUltimaUbicacionConFechaUtc()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.True(resultado.Exito);
        var envio = await entorno.LeerAsync(id);
        Assert.Equal(18.48, envio.UbicacionLatitud);
        Assert.Equal(-69.86, envio.UbicacionLongitud);
        Assert.Equal(entorno.Reloj.AhoraUtc, envio.UbicacionActualizadaEnUtc);
    }

    // RF-SEG-01
    [Fact]
    public async Task ActualizarUbicacionAsync_DosEnvios_SoloConservaLaUltimaUbicacion()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado, EstadoEnvio.EnRuta);
        var servicio = entorno.NuevoServicio();
        await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        entorno.Reloj.AhoraUtc = entorno.Reloj.AhoraUtc.AddSeconds(15);
        // Act
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.41, -69.81);
        // Assert
        var envio = await entorno.LeerAsync(id);
        Assert.Equal(18.41, envio.UbicacionLatitud);
        Assert.Equal(-69.81, envio.UbicacionLongitud);
        Assert.Equal(entorno.Reloj.AhoraUtc, envio.UbicacionActualizadaEnUtc);
    }

    // RF-SEG-02
    [Fact]
    public async Task ActualizarUbicacionAsync_OtroRepartidor_Falla()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(OtroRepartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeNoEsTuEnvio, resultado.Error);
        Assert.Null((await entorno.LeerAsync(id)).UbicacionLatitud);
    }

    // RF-SEG-03
    [Fact]
    public async Task ActualizarUbicacionAsync_EnvioPendiente_Falla()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync();
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
    }

    // RF-SEG-03
    [Fact]
    public async Task ActualizarUbicacionAsync_EnvioEntregado_FallaConMensajeDeEstado()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado, EstadoEnvio.EnRuta, EstadoEnvio.Entregado);
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeEstadoNoPermite, resultado.Error);
    }

    // RF-SEG-03
    [Fact]
    public async Task ActualizarUbicacionAsync_EnvioCancelado_FallaConMensajeDeEstado()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado, EstadoEnvio.Cancelado);
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeEstadoNoPermite, resultado.Error);
    }

    // RF-SEG-04
    [Theory]
    [InlineData(91.0, 0.0)]
    [InlineData(-91.0, 0.0)]
    [InlineData(0.0, 181.0)]
    [InlineData(0.0, -181.0)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(null, 0.0)]
    [InlineData(0.0, null)]
    public async Task ActualizarUbicacionAsync_CoordenadasInvalidas_FallaYNoGuarda(double? latitud, double? longitud)
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var servicio = entorno.NuevoServicio();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, latitud, longitud);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeCoordenadasInvalidas, resultado.Error);
        Assert.Null((await entorno.LeerAsync(id)).UbicacionActualizadaEnUtc);
    }

    // RF-SEG-05
    [Fact]
    public async Task VerSeguimientoAsync_ClienteDueno_VeLaUbicacionYLosSegundos()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        entorno.Reloj.AhoraUtc = entorno.Reloj.AhoraUtc.AddSeconds(45);
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(Cliente, id);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(18.48, resultado.Valor!.Ubicacion!.Latitud);
        Assert.Equal(-69.86, resultado.Valor.Ubicacion.Longitud);
        Assert.Equal(45, resultado.Valor.SegundosDesdeActualizacion);
    }

    // RF-SEG-06
    [Fact]
    public async Task VerSeguimientoAsync_OtroCliente_Falla()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.48, -69.86);
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(OtroCliente, id);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeNoPuedesVerSeguimiento, resultado.Error);
    }

    // RF-SEG-07
    [Fact]
    public async Task VerSeguimientoAsync_EnvioAsignado_CalculaDistanciaHastaLaRecogida()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        var esperada = TarifaEnvio.CalcularDistanciaKm(18.40, -69.80, OrigenLat, OrigenLng);
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(Cliente, id);
        // Assert
        Assert.Equal(esperada, resultado.Valor!.DistanciaRestanteKm);
        Assert.Equal(EstimadorViaje.Minutos(esperada), resultado.Valor.MinutosRestantes);
    }

    // RF-SEG-07
    [Fact]
    public async Task VerSeguimientoAsync_EnvioEnRuta_CalculaDistanciaHastaLaEntrega()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado, EstadoEnvio.EnRuta);
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        var haciaEntrega = TarifaEnvio.CalcularDistanciaKm(18.40, -69.80, DestinoLat, DestinoLng);
        var haciaRecogida = TarifaEnvio.CalcularDistanciaKm(18.40, -69.80, OrigenLat, OrigenLng);
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(Cliente, id);
        // Assert
        Assert.NotEqual(haciaRecogida, haciaEntrega);
        Assert.Equal(haciaEntrega, resultado.Valor!.DistanciaRestanteKm);
        Assert.Equal(EstimadorViaje.Minutos(haciaEntrega), resultado.Valor.MinutosRestantes);
    }

    // RF-SEG-08
    [Fact]
    public async Task VerSeguimientoAsync_EnvioEntregado_NoDevuelveUbicacion()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado, EstadoEnvio.EnRuta);
        await entorno.NuevoServicio().ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        using (var db = new NegocioDbContext(entorno.Opciones))
        {
            var envio = await db.Envios.SingleAsync(e => e.Id == id);
            envio.CambiarEstado(EstadoEnvio.Entregado);
            await db.SaveChangesAsync();
        }
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(Cliente, id);
        // Assert
        Assert.True(resultado.Exito);
        Assert.False(resultado.Valor!.EnCurso);
        Assert.Null(resultado.Valor.Ubicacion);
        Assert.Null(resultado.Valor.DistanciaRestanteKm);
        Assert.Null(resultado.Valor.MinutosRestantes);
    }

    // RF-SEG-09
    [Fact]
    public async Task VerSeguimientoAsync_SinUbicacionTodavia_DevuelveEnCursoSinUbicacion()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        // Act
        var resultado = await entorno.NuevoServicio().VerSeguimientoAsync(Cliente, id);
        // Assert
        Assert.True(resultado.Valor!.EnCurso);
        Assert.Null(resultado.Valor.Ubicacion);
        Assert.NotNull(resultado.Valor.Recogida);
        Assert.NotNull(resultado.Valor.Entrega);
    }

    // RF-SEG-10
    [Fact]
    public async Task ActualizarUbicacionAsync_DosPeticionesAlMismoTiempo_AmbasTerminanSinErrorYQuedaUna()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var primero = entorno.NuevoServicio();
        var segundo = entorno.NuevoServicio();
        // Act
        var resultados = await Task.WhenAll(
            primero.ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80),
            segundo.ActualizarUbicacionAsync(Repartidor, id, 18.41, -69.81));
        // Assert
        Assert.All(resultados, r => Assert.True(r.Exito));
        var envio = await entorno.LeerAsync(id);
        Assert.Contains((envio.UbicacionLatitud, envio.UbicacionLongitud), new[] { ((double?)18.40, (double?)-69.80), ((double?)18.41, (double?)-69.81) });
    }

    // RF-SEG-10
    [Fact]
    public async Task ActualizarUbicacionAsync_ConCambioDeEstadoAlMismoTiempo_NoLanzaExcepcion()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var servicio = entorno.NuevoServicio();
        var cambio = Task.Run(async () =>
        {
            using var db = new NegocioDbContext(entorno.Opciones);
            var envio = await db.Envios.SingleAsync(e => e.Id == id);
            envio.CambiarEstado(EstadoEnvio.EnRuta);
            await db.SaveChangesAsync();
        });
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        await cambio;
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(EstadoEnvio.EnRuta, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-SEG-11
    [Fact]
    public async Task ActualizarUbicacionAsync_LaBaseFalla_DevuelveErrorControlado()
    {
        // Arrange
        var entorno = new Entorno();
        var id = await entorno.CrearEnvioAsync(EstadoEnvio.Asignado);
        var servicio = entorno.NuevoServicioQueFalla();
        // Act
        var resultado = await servicio.ActualizarUbicacionAsync(Repartidor, id, 18.40, -69.80);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioSeguimiento.MensajeIntenteDeNuevo, resultado.Error);
    }
}
