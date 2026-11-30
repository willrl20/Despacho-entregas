using Despacho.Core.Comun;
using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Usuarios;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class MisEntregasTests
{
    private const int RepartidorA = 10;
    private const int RepartidorB = 11;
    private const int SinPermiso = 12;
    private const int Cliente = 30;

    private sealed class RelojAjustable : IReloj
    {
        public DateTime AhoraUtc { get; set; } = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    }

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojAjustable Reloj { get; } = new();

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

    private static async Task<Entorno> CrearEntorno()
    {
        var entorno = new Entorno
        {
            OpcionesCore = new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            OpcionesNegocio = new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        };

        using var coreDb = new CoreDbContext(entorno.OpcionesCore);
        foreach (var id in new[] { RepartidorA, RepartidorB, SinPermiso, Cliente })
            coreDb.Usuarios.Add(new Usuario { Id = id, Correo = $"u{id}@test.com", Rol = Rol.Estandar, Activada = true });
        foreach (var id in new[] { RepartidorA, RepartidorB })
            coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = id, Permiso = Permiso.Repartidor, ConcedidoEnUtc = entorno.Reloj.AhoraUtc });
        await coreDb.SaveChangesAsync();

        return entorno;
    }

    private static async Task<int> CrearEnvioEn(Entorno entorno, ServicioEnvios servicio, int hora)
    {
        entorno.Reloj.AhoraUtc = new DateTime(2026, 11, 1, hora, 0, 0, DateTimeKind.Utc);
        var creado = await servicio.CrearAsync(Cliente, DatosValidos());
        return creado.Valor;
    }

    private static async Task<Envio> CodigosDe(Entorno entorno, int envioId)
    {
        using var db = new NegocioDbContext(entorno.OpcionesNegocio);
        return await db.Envios.AsNoTracking().SingleAsync(e => e.Id == envioId);
    }

    // RF-NEG-02
    [Fact]
    public async Task ListarMisEntregasAsync_VariosRepartidores_SoloDevuelveLosDelRepartidorActual()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var delA = await CrearEnvioEn(entorno, servicio, 10);
        var delB = await CrearEnvioEn(entorno, servicio, 11);
        await CrearEnvioEn(entorno, servicio, 12);
        await servicio.AceptarAsync(RepartidorA, delA);
        await servicio.AceptarAsync(RepartidorB, delB);

        // Act
        var resultado = await servicio.ListarMisEntregasAsync(RepartidorA);

        // Assert
        Assert.True(resultado.Exito);
        var entrega = Assert.Single(resultado.Valor!);
        Assert.Equal(delA, entrega.Id);
        Assert.Equal(RepartidorA, entrega.RepartidorId);
    }

    // RF-NEG-02
    [Fact]
    public async Task ListarMisEntregasAsync_ActivosYTerminados_ActivosPrimeroYCadaGrupoDelMasNuevoAlMasViejo()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var entregado = await CrearEnvioEn(entorno, servicio, 10);
        var asignado = await CrearEnvioEn(entorno, servicio, 11);
        var cancelado = await CrearEnvioEn(entorno, servicio, 12);
        var enRuta = await CrearEnvioEn(entorno, servicio, 13);

        foreach (var id in new[] { entregado, asignado, cancelado, enRuta })
            await servicio.AceptarAsync(RepartidorA, id);

        var codigosEntregado = await CodigosDe(entorno, entregado);
        var codigosEnRuta = await CodigosDe(entorno, enRuta);
        await servicio.MarcarRecogidoAsync(RepartidorA, entregado, codigosEntregado.CodigoRecogida);
        await servicio.ConfirmarEntregaAsync(RepartidorA, entregado, codigosEntregado.CodigoEntrega);
        await servicio.CancelarAsync(Cliente, false, cancelado);
        await servicio.MarcarRecogidoAsync(RepartidorA, enRuta, codigosEnRuta.CodigoRecogida);

        // Act
        var resultado = await servicio.ListarMisEntregasAsync(RepartidorA);

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(new[] { enRuta, asignado, cancelado, entregado }, resultado.Valor!.Select(e => e.Id).ToArray());
        Assert.Equal(new[] { "EnRuta", "Asignado", "Cancelado", "Entregado" }, resultado.Valor!.Select(e => e.Estado).ToArray());
    }

    // RF-NEG-02
    [Fact]
    public async Task ListarMisEntregasAsync_RepartidorSinEntregas_DevuelveListaVacia()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var resultado = await servicio.ListarMisEntregasAsync(RepartidorA);

        // Assert
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Valor!);
    }

    // RF-NEG-02
    [Fact]
    public async Task ListarMisEntregasAsync_UsuarioSinPermisoRepartidor_SeRechaza()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var resultado = await servicio.ListarMisEntregasAsync(SinPermiso);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeSinPermiso, resultado.Error);
    }

    // RF-NEG-02
    [Fact]
    public async Task ListarMisEntregasAsync_DosRepartidoresAlMismoTiempo_CadaUnoRecibeSoloLoSuyo()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var preparacion = entorno.NuevoServicio();
        var delA = await CrearEnvioEn(entorno, preparacion, 10);
        var delB = await CrearEnvioEn(entorno, preparacion, 11);
        await preparacion.AceptarAsync(RepartidorA, delA);
        await preparacion.AceptarAsync(RepartidorB, delB);
        var servicioA = entorno.NuevoServicio();
        var servicioB = entorno.NuevoServicio();

        // Act
        var consultaA = servicioA.ListarMisEntregasAsync(RepartidorA);
        var consultaB = servicioB.ListarMisEntregasAsync(RepartidorB);
        await Task.WhenAll(consultaA, consultaB);

        // Assert
        Assert.Equal(delA, Assert.Single((await consultaA).Valor!).Id);
        Assert.Equal(delB, Assert.Single((await consultaB).Valor!).Id);
    }
}
