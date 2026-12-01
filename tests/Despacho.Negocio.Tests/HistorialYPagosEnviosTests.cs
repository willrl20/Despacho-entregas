using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Chat;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class HistorialYPagosEnviosTests
{
    private const int Cliente = 5;
    private const int Repartidor = 10;
    private const int Extrano = 99;
    private const int Administrador = 1;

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

        public ServicioHistorialEnvio Historial() => new(new NegocioDbContext(OpcionesNegocio));

        public NegocioDbContext Base() => new(OpcionesNegocio);
    }

    private static async Task<(Entorno Entorno, int EnvioId)> CrearEnvioAsync(string metodoPago = "Tarjeta")
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };
        using (var coreDb = new CoreDbContext(entorno.OpcionesCore))
        {
            coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = Repartidor, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
            await coreDb.SaveChangesAsync();
        }

        var creado = await entorno.Envios().CrearAsync(Cliente, new DatosEnvio(
            "Enviar", 18.4861, -69.8571, null, 18.4700, -69.8900, null,
            "Ana Perez", "809-555-1234", "Documentos", "Pequeno", MetodoPago: metodoPago));
        Assert.True(creado.Exito);
        return (entorno, creado.Valor);
    }

    private static async Task EntregarAsync(Entorno entorno, int envioId)
    {
        Assert.True((await entorno.Envios().AceptarAsync(Repartidor, envioId)).Exito);
        Envio envio;
        using (var db = entorno.Base())
            envio = await db.Envios.AsNoTracking().SingleAsync(e => e.Id == envioId);
        Assert.True((await entorno.Envios().MarcarRecogidoAsync(Repartidor, envioId, envio.CodigoRecogida)).Exito);
        Assert.True((await entorno.Envios().ConfirmarEntregaAsync(Repartidor, envioId, envio.CodigoEntrega)).Exito);
    }

    // RF-NEG-01
    [Fact]
    public void Modelo_EnvioSeRelacionaConHistorialPagoYMensajesDeChat()
    {
        // Arrange
        var opciones = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new NegocioDbContext(opciones);
        // Act
        var dependientes = new[] { typeof(HistorialEstadoEnvio), typeof(PagoEnvio), typeof(MensajeChat) }
            .Select(tipo => db.Model.FindEntityType(tipo)!)
            .ToList();
        // Assert
        foreach (var entidad in dependientes)
            Assert.Contains(entidad.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Envio));
        var pago = db.Model.FindEntityType(typeof(PagoEnvio))!.GetForeignKeys().Single();
        Assert.True(pago.IsUnique);
    }

    // RF-NEG-01
    [Fact]
    public async Task CrearAsync_RegistraLaCreacionEnElHistorial()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync();
        // Act
        using var db = entorno.Base();
        var registros = await db.HistorialEstados.Where(h => h.EnvioId == envioId).ToListAsync();
        // Assert
        var registro = Assert.Single(registros);
        Assert.Null(registro.EstadoAnterior);
        Assert.Equal(EstadoEnvio.Pendiente, registro.EstadoNuevo);
        Assert.Equal(Cliente, registro.UsuarioId);
        Assert.Equal(RelojFijo.Ahora, registro.FechaUtc);
    }

    // RF-NEG-01
    [Fact]
    public async Task Entregar_RegistraCadaCambioEnOrdenYCreaElPago()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync("Tarjeta");
        // Act
        await EntregarAsync(entorno, envioId);
        // Assert
        using var db = entorno.Base();
        var envio = await db.Envios.SingleAsync(e => e.Id == envioId);
        var registros = await db.HistorialEstados.Where(h => h.EnvioId == envioId).OrderBy(h => h.Id).ToListAsync();
        Assert.Equal(
            new EstadoEnvio?[] { null, EstadoEnvio.Pendiente, EstadoEnvio.Asignado, EstadoEnvio.EnRuta },
            registros.Select(r => r.EstadoAnterior).ToArray());
        Assert.Equal(
            new[] { EstadoEnvio.Pendiente, EstadoEnvio.Asignado, EstadoEnvio.EnRuta, EstadoEnvio.Entregado },
            registros.Select(r => r.EstadoNuevo).ToArray());
        Assert.All(registros.Skip(1), r => Assert.Equal(Repartidor, r.UsuarioId));

        var pago = await db.Pagos.SingleAsync(p => p.EnvioId == envioId);
        Assert.Equal(MetodoPago.Tarjeta, pago.Metodo);
        Assert.Equal(envio.Costo, pago.Monto);
        Assert.Equal(Repartidor, pago.RepartidorId);
        Assert.Equal(RelojFijo.Ahora, pago.CobradoEnUtc);
    }

    // RF-NEG-01
    [Fact]
    public async Task CancelarAsync_RegistraQuienCanceloYNoCreaPago()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync();
        // Act
        var resultado = await entorno.Envios().CancelarAsync(Cliente, false, envioId);
        // Assert
        Assert.True(resultado.Exito);
        using var db = entorno.Base();
        var ultimo = await db.HistorialEstados.Where(h => h.EnvioId == envioId).OrderBy(h => h.Id).LastAsync();
        Assert.Equal(EstadoEnvio.Pendiente, ultimo.EstadoAnterior);
        Assert.Equal(EstadoEnvio.Cancelado, ultimo.EstadoNuevo);
        Assert.Equal(Cliente, ultimo.UsuarioId);
        Assert.Empty(db.Pagos);
    }

    // RF-NEG-04
    [Fact]
    public void CambiarEstado_TransicionProhibida_NoAgregaNadaAlHistorial()
    {
        // Arrange
        var envio = new Envio();
        // Act
        var cambio = envio.CambiarEstado(EstadoEnvio.Entregado, RelojFijo.Ahora, Repartidor);
        // Assert
        Assert.False(cambio);
        Assert.Equal(EstadoEnvio.Pendiente, envio.Estado);
        Assert.Empty(envio.Historial);
    }

    // RF-NEG-01
    [Fact]
    public async Task ConfirmarEntrega_CodigoIncorrecto_NoRegistraCambioNiPago()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync();
        Assert.True((await entorno.Envios().AceptarAsync(Repartidor, envioId)).Exito);
        // Act
        var resultado = await entorno.Envios().MarcarRecogidoAsync(Repartidor, envioId, "0000-mal");
        // Assert
        Assert.False(resultado.Exito);
        using var db = entorno.Base();
        Assert.Equal(2, await db.HistorialEstados.CountAsync(h => h.EnvioId == envioId));
        Assert.Empty(db.Pagos);
    }

    // RF-NEG-01
    [Fact]
    public async Task VerAsync_ClienteRepartidorYAdministrador_VenHistorialYPago()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync("Efectivo");
        await EntregarAsync(entorno, envioId);
        // Act
        var delCliente = await entorno.Historial().VerAsync(Cliente, false, envioId);
        var delRepartidor = await entorno.Historial().VerAsync(Repartidor, false, envioId);
        var delAdministrador = await entorno.Historial().VerAsync(Administrador, true, envioId);
        // Assert
        Assert.True(delCliente.Exito);
        Assert.True(delRepartidor.Exito);
        Assert.True(delAdministrador.Exito);
        Assert.Equal(new[] { "Pendiente", "Asignado", "EnRuta", "Entregado" }, delCliente.Valor!.Pasos.Select(p => p.EstadoNuevo).ToArray());
        Assert.NotNull(delCliente.Valor.Pago);
        Assert.Equal("Efectivo", delCliente.Valor.Pago!.Metodo);
    }

    // RF-NEG-06
    [Fact]
    public async Task VerAsync_OtroUsuario_NoVeElHistorial()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync();
        // Act
        var ajeno = await entorno.Historial().VerAsync(Extrano, false, envioId);
        var inexistente = await entorno.Historial().VerAsync(Cliente, false, envioId + 100);
        // Assert
        Assert.False(ajeno.Exito);
        Assert.Equal(ServicioHistorialEnvio.MensajeNoPuedesVer, ajeno.Error);
        Assert.False(inexistente.Exito);
    }

    // RF-NEG-01
    [Fact]
    public async Task VerAsync_EnvioSinEntregar_NoTienePago()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync();
        // Act
        var resultado = await entorno.Historial().VerAsync(Cliente, false, envioId);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Single(resultado.Valor!.Pasos);
        Assert.Null(resultado.Valor.Pago);
    }
}
