using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class MetodoPagoEnviosTests
{
    private const int Cliente = 5;
    private const int Repartidor = 10;

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojFijo Reloj { get; } = new();

        public ServicioEnvios NuevoServicio()
        {
            var coreDb = new CoreDbContext(OpcionesCore);
            var negocioDb = new NegocioDbContext(OpcionesNegocio);
            var notificaciones = new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, Reloj), Reloj);
            var permisos = new ServicioPermisos(coreDb, Reloj, notificaciones);
            return new ServicioEnvios(negocioDb, permisos, Reloj, notificaciones);
        }
    }

    private static DatosEnvio DatosValidos() => new DatosEnvio(
        "Enviar",
        18.4861,
        -69.8571,
        "Casa azul",
        18.4700,
        -69.8900,
        "Oficina",
        "Ana Perez",
        "809-555-1234",
        "Documentos",
        "Pequeno");

    private static Entorno CrearEntorno() => new()
    {
        OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
        OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    };

    private static async Task<Envio> EnvioDe(Entorno entorno, int envioId)
    {
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        return await db.Envios.AsNoTracking().SingleAsync(e => e.Id == envioId);
    }

    private static async Task DarPermisoRepartidorAsync(Entorno entorno)
    {
        using var coreDb = new CoreDbContext(entorno.OpcionesCore);
        coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = Repartidor, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
        await coreDb.SaveChangesAsync();
    }

    // RF-NEG-09
    [Fact]
    public async Task CrearAsync_SinMetodoDePago_QuedaEnEfectivo()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var resultado = await servicio.CrearAsync(Cliente, DatosValidos());

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(MetodoPago.Efectivo, (await EnvioDe(entorno, resultado.Valor)).MetodoPago);
    }

    // RF-NEG-09
    [Theory]
    [InlineData("Tarjeta", MetodoPago.Tarjeta)]
    [InlineData(" tarjeta ", MetodoPago.Tarjeta)]
    [InlineData("EFECTIVO", MetodoPago.Efectivo)]
    public async Task CrearAsync_MetodoDePagoValido_SeGuarda(string texto, MetodoPago esperado)
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var resultado = await servicio.CrearAsync(Cliente, DatosValidos() with { MetodoPago = texto });

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(esperado, (await EnvioDe(entorno, resultado.Valor)).MetodoPago);
    }

    // RD-07
    [Theory]
    [InlineData("Bitcoin")]
    [InlineData("1")]
    [InlineData("7")]
    public async Task CrearAsync_MetodoDePagoInvalido_SeRechazaSinGuardar(string texto)
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var resultado = await servicio.CrearAsync(Cliente, DatosValidos() with { MetodoPago = texto });

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeMetodoPagoInvalido, resultado.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Empty(await db.Envios.ToListAsync());
    }

    // RF-NEG-09
    [Fact]
    public async Task MetodoDePago_LoVenElClienteYElRepartidorEnCadaPaso()
    {
        // Arrange
        var entorno = CrearEntorno();
        await DarPermisoRepartidorAsync(entorno);
        var creado = await entorno.NuevoServicio().CrearAsync(Cliente, DatosValidos() with { MetodoPago = "Tarjeta" });
        Assert.True(creado.Exito);

        // Act
        var disponibles = await entorno.NuevoServicio().ListarDisponiblesAsync(Repartidor);
        var aceptado = await entorno.NuevoServicio().AceptarAsync(Repartidor, creado.Valor);
        var ruta = await entorno.NuevoServicio().VerRutaAsync(Repartidor, creado.Valor);
        var entregas = await entorno.NuevoServicio().ListarMisEntregasAsync(Repartidor);
        var delCliente = await entorno.NuevoServicio().ListarDeClienteAsync(Cliente);

        // Assert
        Assert.True(aceptado.Exito);
        Assert.Equal("Tarjeta", Assert.Single(disponibles.Valor!).MetodoPago);
        Assert.Equal("Tarjeta", ruta.Valor!.MetodoPago);
        Assert.Equal("Tarjeta", Assert.Single(entregas.Valor!).MetodoPago);
        Assert.Equal("Tarjeta", Assert.Single(delCliente).MetodoPago);
    }
}
