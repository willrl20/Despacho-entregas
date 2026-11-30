using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

// Dos peticiones al mismo tiempo sobre el mismo envío. Para simularlo, el primer contexto lee el envío
// antes de que el segundo lo guarde: así el primero trabaja con un estado que ya no es el real.
public class ConcurrenciaEnviosTests
{
    private const int Cliente = 5;
    private const int RepartidorA = 10;
    private const int RepartidorB = 11;

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojFijo Reloj { get; } = new();

        public ServicioEnvios Servicio(NegocioDbContext negocioDb)
        {
            var coreDb = new CoreDbContext(OpcionesCore);
            var notificaciones = new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, Reloj), Reloj);
            var permisos = new ServicioPermisos(coreDb, Reloj, notificaciones);
            return new ServicioEnvios(negocioDb, permisos, Reloj, notificaciones);
        }

        public NegocioDbContext NuevoContexto() => new(OpcionesNegocio);
    }

    private static async Task<(Entorno Entorno, int EnvioId)> CrearEnvioPendienteAsync()
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };

        using (var coreDb = new CoreDbContext(entorno.OpcionesCore))
        {
            foreach (var id in new[] { RepartidorA, RepartidorB })
                coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = id, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
            await coreDb.SaveChangesAsync();
        }

        using var negocioDb = entorno.NuevoContexto();
        var creado = await entorno.Servicio(negocioDb).CrearAsync(Cliente, new DatosEnvio(
            "Enviar", 18.4861, -69.8571, "Casa azul", 18.4700, -69.8900, "Oficina",
            "Ana Perez", "809-555-1234", "Documentos", "Pequeno"));
        Assert.True(creado.Exito);
        return (entorno, creado.Valor);
    }

    private static async Task<Envio> EnvioActualAsync(Entorno entorno, int envioId)
    {
        using var db = entorno.NuevoContexto();
        return await db.Envios.AsNoTracking().SingleAsync(e => e.Id == envioId);
    }

    // RF-NEG-05 RD-07
    [Fact]
    public async Task AceptarAsync_DosRepartidoresALaVez_SoloUnoSeLoQuedaYElOtroRecibeNoDisponible()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioPendienteAsync();
        using var dbA = entorno.NuevoContexto();
        using var dbB = entorno.NuevoContexto();
        await dbA.Envios.FindAsync(envioId); // A ya leyó el envío como Pendiente.

        // Act
        var deB = await entorno.Servicio(dbB).AceptarAsync(RepartidorB, envioId);
        var deA = await entorno.Servicio(dbA).AceptarAsync(RepartidorA, envioId);

        // Assert
        Assert.True(deB.Exito);
        Assert.False(deA.Exito);
        Assert.Equal(ServicioEnvios.MensajeNoDisponible, deA.Error);
        var envio = await EnvioActualAsync(entorno, envioId);
        Assert.Equal(EstadoEnvio.Asignado, envio.Estado);
        Assert.Equal(RepartidorB, envio.RepartidorId);
    }

    // RF-NEG-05
    [Fact]
    public async Task AceptarAsync_ElClienteCancelaMientrasElRepartidorAcepta_ElRepartidorRecibeNoDisponible()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioPendienteAsync();
        using var dbRepartidor = entorno.NuevoContexto();
        using var dbCliente = entorno.NuevoContexto();
        await dbRepartidor.Envios.FindAsync(envioId);

        // Act
        var cancelado = await entorno.Servicio(dbCliente).CancelarAsync(Cliente, false, envioId);
        var aceptado = await entorno.Servicio(dbRepartidor).AceptarAsync(RepartidorA, envioId);

        // Assert
        Assert.True(cancelado.Exito);
        Assert.False(aceptado.Exito);
        Assert.Equal(ServicioEnvios.MensajeNoDisponible, aceptado.Error);
        var envio = await EnvioActualAsync(entorno, envioId);
        Assert.Equal(EstadoEnvio.Cancelado, envio.Estado);
        Assert.Null(envio.RepartidorId);
    }

    // RF-NEG-06
    [Fact]
    public async Task CancelarAsync_UnRepartidorLoAceptoMientrasElClienteCancela_SeCancelaConElEstadoReal()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioPendienteAsync();
        using var dbCliente = entorno.NuevoContexto();
        using var dbRepartidor = entorno.NuevoContexto();
        await dbCliente.Envios.FindAsync(envioId);

        // Act
        var aceptado = await entorno.Servicio(dbRepartidor).AceptarAsync(RepartidorA, envioId);
        var cancelado = await entorno.Servicio(dbCliente).CancelarAsync(Cliente, false, envioId);

        // Assert
        Assert.True(aceptado.Exito);
        Assert.True(cancelado.Exito);
        Assert.Equal(EstadoEnvio.Cancelado, (await EnvioActualAsync(entorno, envioId)).Estado);
    }

    // RF-NEG-06
    [Fact]
    public async Task CancelarAsync_ElRepartidorYaLoRecogioMientrasElClienteCancela_NoSeCancela()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioPendienteAsync();
        using (var db = entorno.NuevoContexto())
            Assert.True((await entorno.Servicio(db).AceptarAsync(RepartidorA, envioId)).Exito);
        using var dbCliente = entorno.NuevoContexto();
        await dbCliente.Envios.FindAsync(envioId); // El cliente lo ve Asignado.
        using (var db = entorno.NuevoContexto())
        {
            var envio = await db.Envios.SingleAsync(e => e.Id == envioId);
            envio.CambiarEstado(EstadoEnvio.EnRuta); // El repartidor lo recoge.
            await db.SaveChangesAsync();
        }

        // Act
        var cancelado = await entorno.Servicio(dbCliente).CancelarAsync(Cliente, false, envioId);

        // Assert
        Assert.False(cancelado.Exito);
        Assert.Equal(ServicioEnvios.MensajeTransicionInvalida, cancelado.Error);
        Assert.Equal(EstadoEnvio.EnRuta, (await EnvioActualAsync(entorno, envioId)).Estado);
    }
}
