using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Documentos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Usuarios;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class RepartidorEnvioTests
{
    private const int Cliente = 5;
    private const int OtroCliente = 6;
    private const int Repartidor = 10;

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojFijo Reloj { get; } = new();

        public ServicioEnvios Envios()
        {
            var coreDb = new CoreDbContext(OpcionesCore);
            var notificaciones = new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, Reloj), Reloj);
            return new ServicioEnvios(new NegocioDbContext(OpcionesNegocio), new ServicioPermisos(coreDb, Reloj, notificaciones), Reloj, notificaciones);
        }

        public ServicioRepartidorEnvio Servicio() => new(new NegocioDbContext(OpcionesNegocio), new CoreDbContext(OpcionesCore));

        public async Task AgregarAsync(params object[] entidades)
        {
            using var db = new CoreDbContext(OpcionesCore);
            db.AddRange(entidades);
            await db.SaveChangesAsync();
        }
    }

    private static Documento Vehiculo(string nombre, int minutos, bool eliminado = false) => new()
    {
        Nombre = nombre,
        TipoContenido = "text/plain",
        TamanoBytes = 10,
        SubidoEnUtc = RelojFijo.Ahora.AddMinutes(minutos),
        PropietarioId = Repartidor,
        NombreAlmacenado = Guid.NewGuid().ToString(),
        Eliminado = eliminado
    };

    private static async Task<(Entorno Entorno, int EnvioId)> CrearEnvioAsync(bool aceptado)
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };
        await entorno.AgregarAsync(
            new PermisoConcedido { UsuarioId = Repartidor, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora },
            new Usuario { Id = Repartidor, Correo = "luis@test.com", Nombre = "Luis Martínez", HashContrasena = "x", Activada = true });

        var creado = await entorno.Envios().CrearAsync(Cliente, new DatosEnvio(
            "Enviar", 18.4861, -69.8571, null, 18.4700, -69.8900, null,
            "Ana Perez", "809-555-1234", "Documentos", "Pequeno"));
        Assert.True(creado.Exito);
        if (aceptado)
            Assert.True((await entorno.Envios().AceptarAsync(Repartidor, creado.Valor)).Exito);
        return (entorno, creado.Valor);
    }

    private static async Task CambiarEstadoAsync(Entorno entorno, int envioId, params EstadoEnvio[] estados)
    {
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        var envio = await db.Envios.SingleAsync(e => e.Id == envioId);
        foreach (var estado in estados)
            Assert.True(envio.CambiarEstado(estado));
        await db.SaveChangesAsync();
    }

    // RF-REPARTIDOR-01
    [Fact]
    public async Task VerAsync_EnvioAceptado_DevuelveNombreYVehiculoMasReciente()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        await entorno.AgregarAsync(
            Vehiculo("Vehículo - Motor Honda CG 150, placa K1234567, color Rojo.txt", 1),
            Vehiculo("Vehículo - Carro Toyota Corolla, placa A765432, color Gris.txt", 5),
            Vehiculo("Vehículo - Bicicleta Trek, placa X1, color Azul.txt", 9, eliminado: true),
            Vehiculo("Cédula - frente.jpg", 20));
        // Act
        var resultado = await entorno.Servicio().VerAsync(Cliente, envioId);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(new RepartidorDelEnvio("Luis Martínez", "Carro Toyota Corolla, placa A765432, color Gris", null, 0), resultado.Valor);
    }

    // RF-REPARTIDOR-01
    [Fact]
    public async Task VerAsync_EnRutaYEntregado_SigueMostrandoAlRepartidor()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        // Act
        await CambiarEstadoAsync(entorno, envioId, EstadoEnvio.EnRuta);
        var enRuta = await entorno.Servicio().VerAsync(Cliente, envioId);
        await CambiarEstadoAsync(entorno, envioId, EstadoEnvio.Entregado);
        var entregado = await entorno.Servicio().VerAsync(Cliente, envioId);
        // Assert
        Assert.Equal("Luis Martínez", enRuta.Valor?.Nombre);
        Assert.Equal("Luis Martínez", entregado.Valor?.Nombre);
        Assert.Null(entregado.Valor?.Vehiculo);
    }

    // RF-REPARTIDOR-02
    [Fact]
    public async Task VerAsync_EnvioPendiente_NoTieneRepartidor()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: false);
        // Act
        var resultado = await entorno.Servicio().VerAsync(Cliente, envioId);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Null(resultado.Valor);
    }

    // RF-REPARTIDOR-02
    [Fact]
    public async Task VerAsync_EnvioCanceladoTrasAceptar_YaNoMuestraAlRepartidor()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        await CambiarEstadoAsync(entorno, envioId, EstadoEnvio.Cancelado);
        // Act
        var resultado = await entorno.Servicio().VerAsync(Cliente, envioId);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Null(resultado.Valor);
    }

    // RF-REPARTIDOR-03
    [Fact]
    public async Task VerAsync_OtroCliente_NoPuedeVerAlRepartidor()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        // Act
        var ajeno = await entorno.Servicio().VerAsync(OtroCliente, envioId);
        var inexistente = await entorno.Servicio().VerAsync(Cliente, envioId + 100);
        // Assert
        Assert.False(ajeno.Exito);
        Assert.Equal(ServicioRepartidorEnvio.MensajeNoPuedesVer, ajeno.Error);
        Assert.False(inexistente.Exito);
    }

    // RF-REPARTIDOR-01
    [Fact]
    public async Task VerAsync_RepartidorSinNombre_DevuelveNombreVacio()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        using (var db = new CoreDbContext(entorno.OpcionesCore))
        {
            (await db.Usuarios.SingleAsync()).Nombre = null;
            await db.SaveChangesAsync();
        }
        // Act
        var resultado = await entorno.Servicio().VerAsync(Cliente, envioId);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Null(resultado.Valor!.Nombre);
    }
}
