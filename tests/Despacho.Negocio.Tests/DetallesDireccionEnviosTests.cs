using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class DetallesDireccionEnviosTests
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

    // RF-NEG-02
    [Fact]
    public async Task CrearAsync_EdificioSinNombre_SeRechaza()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var datos = DatosValidos() with { OrigenTipoLugar = "Edificio", OrigenEdificio = "   " };

        // Act
        var resultado = await servicio.CrearAsync(Cliente, datos);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeEdificioSinNombre, resultado.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Empty(await db.Envios.ToListAsync());
    }

    // RD-07
    [Fact]
    public async Task CrearAsync_TipoLugarInvalido_SeRechaza()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var datos = DatosValidos() with { OrigenTipoLugar = "Castillo" };

        // Act
        var resultado = await servicio.CrearAsync(Cliente, datos);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeTipoLugarInvalido, resultado.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Empty(await db.Envios.ToListAsync());
    }

    // RF-NEG-02
    [Fact]
    public async Task CrearAsync_DetallesValidos_SeGuardanYSeDevuelvenAlClienteYAlRepartidor()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var datos = DatosValidos() with
        {
            OrigenTipoLugar = "Edificio",
            OrigenEdificio = "Torre Gaspar",
            OrigenPiso = "5",
            OrigenApartamento = "5B",
            OrigenIndicaciones = "En el lobby, con el portero",
            DestinoTipoLugar = "Casa",
            DestinoIndicaciones = "Frente al parque"
        };

        // Act
        var creado = await servicio.CrearAsync(Cliente, datos);
        Assert.True(creado.Exito);
        var envio = await EnvioDe(entorno, creado.Valor);

        using (var db = new NegocioDbContext(entorno.OpcionesNegocio))
        {
            var asignado = await db.Envios.FindAsync(creado.Valor);
            asignado!.CambiarEstado(EstadoEnvio.Asignado);
            asignado.RepartidorId = Repartidor;
            await db.SaveChangesAsync();
        }

        var servicioConsulta = entorno.NuevoServicio();
        var ruta = await servicioConsulta.VerRutaAsync(Repartidor, creado.Valor);
        var delCliente = await servicioConsulta.ListarDeClienteAsync(Cliente);

        // Assert
        Assert.Equal(TipoLugar.Edificio, envio.OrigenTipoLugar);
        Assert.Equal("Torre Gaspar", envio.OrigenEdificio);
        Assert.Equal("5", envio.OrigenPiso);
        Assert.Equal("5B", envio.OrigenApartamento);
        Assert.Equal("En el lobby, con el portero", envio.OrigenIndicaciones);
        Assert.Equal(TipoLugar.Casa, envio.DestinoTipoLugar);
        Assert.Equal("Frente al parque", envio.DestinoIndicaciones);

        Assert.True(ruta.Exito);
        Assert.Equal("Edificio", ruta.Valor!.OrigenTipoLugar);
        Assert.Equal("Torre Gaspar", ruta.Valor.OrigenEdificio);
        Assert.Equal("5", ruta.Valor.OrigenPiso);
        Assert.Equal("5B", ruta.Valor.OrigenApartamento);
        Assert.Equal("En el lobby, con el portero", ruta.Valor.OrigenIndicaciones);
        Assert.Equal("Casa", ruta.Valor.DestinoTipoLugar);
        Assert.Equal("Frente al parque", ruta.Valor.DestinoIndicaciones);

        var cliente = Assert.Single(delCliente);
        Assert.Equal("Edificio", cliente.OrigenTipoLugar);
        Assert.Equal("Torre Gaspar", cliente.OrigenEdificio);
        Assert.Equal("Casa", cliente.DestinoTipoLugar);
        Assert.Equal("Frente al parque", cliente.DestinoIndicaciones);
    }

    // RF-NEG-02
    [Fact]
    public async Task CrearAsync_SinTipoLugar_GuardaOtro()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var creado = await servicio.CrearAsync(Cliente, DatosValidos());
        Assert.True(creado.Exito);
        var envio = await EnvioDe(entorno, creado.Valor);

        // Assert
        Assert.Equal(TipoLugar.Otro, envio.OrigenTipoLugar);
        Assert.Equal(TipoLugar.Otro, envio.DestinoTipoLugar);
        Assert.Null(envio.OrigenEdificio);
        Assert.Null(envio.DestinoEdificio);
    }

    // RD-07
    [Fact]
    public async Task CrearAsync_DosEnviosConDetallesAlMismoTiempo_GuardaCadaDetalle()
    {
        // Arrange
        var entorno = CrearEntorno();
        var servicioA = entorno.NuevoServicio();
        var servicioB = entorno.NuevoServicio();
        var datosA = DatosValidos() with { OrigenTipoLugar = "Edificio", OrigenEdificio = "Torre A" };
        var datosB = DatosValidos() with { DestinoTipoLugar = "Negocio", DestinoIndicaciones = "Local 2" };

        // Act
        var tareaA = servicioA.CrearAsync(1, datosA);
        var tareaB = servicioB.CrearAsync(2, datosB);
        await Task.WhenAll(tareaA, tareaB);

        // Assert
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        var envios = await db.Envios.OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(2, envios.Count);
        Assert.Contains(envios, e => e.ClienteId == 1 && e.OrigenEdificio == "Torre A");
        Assert.Contains(envios, e => e.ClienteId == 2 && e.DestinoIndicaciones == "Local 2");
    }
}
