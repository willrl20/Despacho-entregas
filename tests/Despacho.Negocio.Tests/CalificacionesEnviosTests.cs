using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Usuarios;
using Despacho.Negocio.Calificaciones;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class CalificacionesEnviosTests
{
    private const int Cliente = 5;
    private const int OtroCliente = 6;
    private const int Repartidor = 10;
    private const int SinPermiso = 77;

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojFijo Reloj { get; } = new();

        private (CoreDbContext Core, ServicioNotificaciones Notificaciones) Core()
        {
            var coreDb = new CoreDbContext(OpcionesCore);
            return (coreDb, new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, Reloj), Reloj));
        }

        public ServicioEnvios Envios()
        {
            var (coreDb, notificaciones) = Core();
            return new ServicioEnvios(new NegocioDbContext(OpcionesNegocio), new ServicioPermisos(coreDb, Reloj, notificaciones), Reloj, notificaciones);
        }

        public ServicioCalificaciones Calificaciones(IServicioNotificaciones? notificaciones = null)
        {
            var (coreDb, reales) = Core();
            return new ServicioCalificaciones(new NegocioDbContext(OpcionesNegocio), new ServicioPermisos(coreDb, Reloj, reales), notificaciones ?? reales, Reloj);
        }
    }

    private static Entorno NuevoEntorno()
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };
        using var coreDb = new CoreDbContext(entorno.OpcionesCore);
        coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = Repartidor, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
        // Las notificaciones solo se crean para usuarios que existen.
        coreDb.Usuarios.Add(new Usuario { Id = Repartidor, Correo = "repartidor@test.com", HashContrasena = "x", Activada = true });
        coreDb.SaveChanges();
        return entorno;
    }

    private static async Task<int> CrearEnvioAsync(Entorno entorno, params EstadoEnvio[] estadosDespuesDeAceptar)
    {
        var creado = await entorno.Envios().CrearAsync(Cliente, new DatosEnvio(
            "Enviar", 18.4861, -69.8571, null, 18.4700, -69.8900, null,
            "Ana Perez", "809-555-1234", "Documentos", "Pequeno"));
        Assert.True(creado.Exito);
        Assert.True((await entorno.Envios().AceptarAsync(Repartidor, creado.Valor)).Exito);

        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        var envio = await db.Envios.SingleAsync(e => e.Id == creado.Valor);
        foreach (var estado in estadosDespuesDeAceptar)
            Assert.True(envio.CambiarEstado(estado));
        await db.SaveChangesAsync();
        return creado.Valor;
    }

    private static Task<int> CrearEntregadoAsync(Entorno entorno) =>
        CrearEnvioAsync(entorno, EstadoEnvio.EnRuta, EstadoEnvio.Entregado);

    // RF-CAL-01
    [Fact]
    public async Task CalificarAsync_EnvioEntregado_GuardaEstrellasYComentarioYAvisaAlRepartidor()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 4, "  Muy amable  ");
        // Assert
        Assert.True(resultado.Exito);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        var envio = await db.Envios.SingleAsync(e => e.Id == envioId);
        Assert.Equal(4, envio.Calificacion);
        Assert.Equal("Muy amable", envio.ComentarioCalificacion);
        Assert.Equal(RelojFijo.Ahora, envio.CalificadoEnUtc);
        using var coreDb = new CoreDbContext(entorno.OpcionesCore);
        Assert.Contains(coreDb.Notificaciones, n => n.DestinatarioId == Repartidor && n.Titulo == ServicioCalificaciones.TituloNuevaCalificacion);
    }

    // RF-CAL-01
    [Fact]
    public async Task CalificarAsync_SinComentario_GuardaSoloLasEstrellas()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 5, "   ");
        // Assert
        Assert.True(resultado.Exito);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Null((await db.Envios.SingleAsync()).ComentarioCalificacion);
    }

    // RF-CAL-02
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-3)]
    public async Task CalificarAsync_EstrellasFueraDeRango_NoGuarda(int? estrellas)
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, estrellas, null);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeEstrellasInvalidas, resultado.Error);
    }

    // RF-CAL-02
    [Fact]
    public async Task CalificarAsync_ComentarioMuyLargo_NoGuarda()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 5, new string('a', ServicioCalificaciones.LargoMaximoComentario + 1));
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeComentarioLargo, resultado.Error);
    }

    // RF-CAL-03
    [Fact]
    public async Task CalificarAsync_EnvioTodaviaEnRuta_NoPermiteCalificar()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEnvioAsync(entorno, EstadoEnvio.EnRuta);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 5, null);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeNoEntregado, resultado.Error);
    }

    // RF-CAL-03
    [Fact]
    public async Task CalificarAsync_OtroCliente_NoPuedeCalificar()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var ajeno = await entorno.Calificaciones().CalificarAsync(OtroCliente, envioId, 1, null);
        var elRepartidor = await entorno.Calificaciones().CalificarAsync(Repartidor, envioId, 5, null);
        // Assert
        Assert.False(ajeno.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeNoEsTuEnvio, ajeno.Error);
        Assert.False(elRepartidor.Exito);
    }

    // RF-CAL-04
    [Fact]
    public async Task CalificarAsync_SegundaVez_NoCambiaLaPrimeraCalificacion()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 5, null);
        // Act
        var resultado = await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 1, null);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeYaCalificado, resultado.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Equal(5, (await db.Envios.SingleAsync()).Calificacion);
    }

    // RF-CAL-04
    [Fact]
    public async Task CalificarAsync_DosAlMismoTiempo_SoloGuardaLaPrimera()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        using var dbPrimero = new NegocioDbContext(entorno.OpcionesNegocio);
        using var dbSegundo = new NegocioDbContext(entorno.OpcionesNegocio);
        var (coreDb, notificaciones) = (new CoreDbContext(entorno.OpcionesCore), new NotificacionesQueFallan());
        var permisos = new ServicioPermisos(coreDb, entorno.Reloj, new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, entorno.Reloj), entorno.Reloj));
        var primero = new ServicioCalificaciones(dbPrimero, permisos, notificaciones, entorno.Reloj);
        var segundo = new ServicioCalificaciones(dbSegundo, permisos, notificaciones, entorno.Reloj);
        await dbSegundo.Envios.FindAsync(envioId);
        // Act
        var resultadoPrimero = await primero.CalificarAsync(Cliente, envioId, 5, null);
        var resultadoSegundo = await segundo.CalificarAsync(Cliente, envioId, 1, null);
        // Assert
        Assert.True(resultadoPrimero.Exito);
        Assert.False(resultadoSegundo.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeYaCalificado, resultadoSegundo.Error);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Equal(5, (await db.Envios.SingleAsync()).Calificacion);
    }

    // RF-CAL-01
    [Fact]
    public async Task CalificarAsync_FallaElAviso_LaCalificacionIgualQuedaGuardada()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones(new NotificacionesQueFallan()).CalificarAsync(Cliente, envioId, 3, null);
        // Assert
        Assert.True(resultado.Exito);
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        Assert.Equal(3, (await db.Envios.SingleAsync()).Calificacion);
    }

    // RF-CAL-05
    [Fact]
    public async Task ResumenDeRepartidorAsync_ConCalificaciones_DevuelvePromedioYLasMasRecientes()
    {
        // Arrange
        var entorno = NuevoEntorno();
        foreach (var estrellas in new[] { 5, 4, 4 })
        {
            var envioId = await CrearEntregadoAsync(entorno);
            await entorno.Calificaciones().CalificarAsync(Cliente, envioId, estrellas, estrellas == 5 ? "Excelente" : null);
        }
        await CrearEntregadoAsync(entorno);
        // Act
        var resultado = await entorno.Calificaciones().ResumenDeRepartidorAsync(Repartidor);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(4.3, resultado.Valor!.Promedio);
        Assert.Equal(3, resultado.Valor.Cantidad);
        Assert.Equal(3, resultado.Valor.Recientes.Count);
        Assert.Contains(resultado.Valor.Recientes, c => c.Estrellas == 5 && c.Comentario == "Excelente");
    }

    // RF-CAL-05
    [Fact]
    public async Task ResumenDeRepartidorAsync_SinCalificaciones_PromedioVacio()
    {
        // Arrange
        var entorno = NuevoEntorno();
        // Act
        var resultado = await entorno.Calificaciones().ResumenDeRepartidorAsync(Repartidor);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Null(resultado.Valor!.Promedio);
        Assert.Equal(0, resultado.Valor.Cantidad);
        Assert.Empty(resultado.Valor.Recientes);
    }

    // RF-CAL-05
    [Fact]
    public async Task ResumenDeRepartidorAsync_SinPermisoDeRepartidor_Falla()
    {
        // Arrange
        var entorno = NuevoEntorno();
        // Act
        var resultado = await entorno.Calificaciones().ResumenDeRepartidorAsync(SinPermiso);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioCalificaciones.MensajeSinPermiso, resultado.Error);
    }

    // RF-CAL-06
    [Fact]
    public async Task VerAsync_RepartidorCalificado_ElClienteVeSuPromedio()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var entregado = await CrearEntregadoAsync(entorno);
        await entorno.Calificaciones().CalificarAsync(Cliente, entregado, 5, null);
        var enCurso = await CrearEnvioAsync(entorno);
        var servicio = new ServicioRepartidorEnvio(new NegocioDbContext(entorno.OpcionesNegocio), new CoreDbContext(entorno.OpcionesCore));
        // Act
        var resultado = await servicio.VerAsync(Cliente, enCurso);
        // Assert
        Assert.Equal(5.0, resultado.Valor!.Promedio);
        Assert.Equal(1, resultado.Valor.Calificaciones);
    }

    // RF-CAL-06
    [Fact]
    public async Task ListarDeClienteAsync_IncluyeLaCalificacionDelEnvio()
    {
        // Arrange
        var entorno = NuevoEntorno();
        var envioId = await CrearEntregadoAsync(entorno);
        await entorno.Calificaciones().CalificarAsync(Cliente, envioId, 4, null);
        // Act
        var envios = await entorno.Envios().ListarDeClienteAsync(Cliente);
        // Assert
        Assert.Equal(4, envios.Single().Calificacion);
    }
}
