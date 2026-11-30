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

public class ChatEnviosTests
{
    private const int Cliente = 5;
    private const int Repartidor = 10;
    private const int OtroRepartidor = 11;
    private const int Extrano = 99;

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

        public ServicioChat Chat() => new(new NegocioDbContext(OpcionesNegocio), Reloj);
    }

    private static async Task<(Entorno Entorno, int EnvioId)> CrearEnvioAsync(bool aceptado)
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };
        using (var coreDb = new CoreDbContext(entorno.OpcionesCore))
        {
            foreach (var id in new[] { Repartidor, OtroRepartidor })
                coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = id, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
            await coreDb.SaveChangesAsync();
        }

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

    // RF-CHAT-01
    [Fact]
    public async Task EnviarAsync_ClienteYRepartidorConversan_CadaUnoVeLaConversacionEnOrden()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);

        // Act
        await entorno.Chat().EnviarAsync(Cliente, envioId, "  Estoy en la recepción  ");
        await entorno.Chat().EnviarAsync(Repartidor, envioId, "Voy en camino");
        var delCliente = await entorno.Chat().VerAsync(Cliente, envioId, null);
        var delRepartidor = await entorno.Chat().VerAsync(Repartidor, envioId, null);

        // Assert
        Assert.True(delCliente.Exito);
        Assert.True(delCliente.Valor!.PuedeEscribir);
        Assert.Collection(delCliente.Valor.Mensajes,
            m => { Assert.Equal("Estoy en la recepción", m.Texto); Assert.True(m.EsMio); Assert.Equal(ServicioChat.AutorCliente, m.Autor); Assert.Equal(RelojFijo.Ahora, m.EnviadoEnUtc); },
            m => { Assert.Equal("Voy en camino", m.Texto); Assert.False(m.EsMio); Assert.Equal(ServicioChat.AutorRepartidor, m.Autor); });
        Assert.Collection(delRepartidor.Valor!.Mensajes,
            m => Assert.False(m.EsMio),
            m => Assert.True(m.EsMio));
    }

    // RF-CHAT-01
    [Fact]
    public async Task VerAsync_DespuesDeId_DevuelveSoloLosNuevos()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        var primero = await entorno.Chat().EnviarAsync(Cliente, envioId, "Hola");
        await entorno.Chat().EnviarAsync(Repartidor, envioId, "Ya salgo");

        // Act
        var nuevos = await entorno.Chat().VerAsync(Cliente, envioId, primero.Valor!.Id);

        // Assert
        Assert.Equal("Ya salgo", Assert.Single(nuevos.Valor!.Mensajes).Texto);
    }

    // RF-CHAT-02
    [Theory]
    [InlineData(OtroRepartidor)]
    [InlineData(Extrano)]
    public async Task VerYEnviar_QuienNoParticipa_NoPuedeLeerNiEscribir(int usuario)
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        await entorno.Chat().EnviarAsync(Cliente, envioId, "Dato privado");

        // Act
        var ver = await entorno.Chat().VerAsync(usuario, envioId, null);
        var enviar = await entorno.Chat().EnviarAsync(usuario, envioId, "Hola");

        // Assert
        Assert.Equal(ServicioChat.MensajeNoEsTuEnvio, ver.Error);
        Assert.Equal(ServicioChat.MensajeNoEsTuEnvio, enviar.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Single(await db.MensajesChat.ToListAsync());
    }

    // RF-CHAT-02
    [Fact]
    public async Task EnviarAsync_EnvioSinRepartidor_NoHayChatTodavia()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: false);

        // Act
        var resultado = await entorno.Chat().EnviarAsync(Cliente, envioId, "Hola");

        // Assert
        Assert.Equal(ServicioChat.MensajeSinRepartidor, resultado.Error);
    }

    // RF-CHAT-02
    [Fact]
    public async Task EnviarAsync_EnvioQueNoExiste_Falla()
    {
        // Arrange
        var (entorno, _) = await CrearEnvioAsync(aceptado: true);

        // Act
        var resultado = await entorno.Chat().EnviarAsync(Cliente, 9999, "Hola");

        // Assert
        Assert.Equal(ServicioChat.MensajeNoEsTuEnvio, resultado.Error);
    }

    // RF-CHAT-03
    [Fact]
    public async Task EnviarAsync_EnvioEntregado_QuedaSoloParaLeer()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);
        await entorno.Chat().EnviarAsync(Cliente, envioId, "Gracias");
        await CambiarEstadoAsync(entorno, envioId, EstadoEnvio.EnRuta, EstadoEnvio.Entregado);

        // Act
        var enviar = await entorno.Chat().EnviarAsync(Cliente, envioId, "¿Llegó?");
        var ver = await entorno.Chat().VerAsync(Cliente, envioId, null);

        // Assert
        Assert.Equal(ServicioChat.MensajeCerrado, enviar.Error);
        Assert.False(ver.Valor!.PuedeEscribir);
        Assert.Equal("Gracias", Assert.Single(ver.Valor.Mensajes).Texto);
    }

    // RD-07
    [Theory]
    [InlineData(null, ServicioChat.MensajeVacio)]
    [InlineData("", ServicioChat.MensajeVacio)]
    [InlineData("    ", ServicioChat.MensajeVacio)]
    public async Task EnviarAsync_TextoVacio_SeRechaza(string? texto, string esperado)
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);

        // Act
        var resultado = await entorno.Chat().EnviarAsync(Cliente, envioId, texto);

        // Assert
        Assert.Equal(esperado, resultado.Error);
    }

    // RD-07
    [Fact]
    public async Task EnviarAsync_TextoDe501Caracteres_SeRechazaYDe500SeAcepta()
    {
        // Arrange
        var (entorno, envioId) = await CrearEnvioAsync(aceptado: true);

        // Act
        var largo = await entorno.Chat().EnviarAsync(Cliente, envioId, new string('a', ServicioChat.LargoMaximo + 1));
        var justo = await entorno.Chat().EnviarAsync(Cliente, envioId, new string('a', ServicioChat.LargoMaximo));

        // Assert
        Assert.Equal(ServicioChat.MensajeLargo, largo.Error);
        Assert.True(justo.Exito);
    }
}
