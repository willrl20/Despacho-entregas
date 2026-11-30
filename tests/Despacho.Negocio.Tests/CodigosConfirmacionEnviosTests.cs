using System.Text.Json;
using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Usuarios;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class CodigosConfirmacionEnviosTests
{
    private const int ClienteId = 30;
    private const int OtroClienteId = 31;
    private const int RepartidorId = 10;

    private sealed class Entorno
    {
        public required DbContextOptions<CoreDbContext> OpcionesCore { get; init; }
        public required DbContextOptions<NegocioDbContext> OpcionesNegocio { get; init; }
        public RelojFijo Reloj { get; } = new();

        public ServicioEnvios NuevoServicio(IServicioNotificaciones? notificaciones = null)
        {
            var coreDb = new CoreDbContext(OpcionesCore);
            var negocioDb = new NegocioDbContext(OpcionesNegocio);
            var avisos = notificaciones ?? new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, Reloj), Reloj);
            var permisos = new ServicioPermisos(coreDb, Reloj, avisos);
            return new ServicioEnvios(negocioDb, permisos, Reloj, avisos);
        }

        public async Task<Envio> LeerAsync(int envioId)
        {
            using var db = new NegocioDbContext(OpcionesNegocio);
            return await db.Envios.AsNoTracking().SingleAsync(e => e.Id == envioId);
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
        foreach (var id in new[] { RepartidorId, ClienteId, OtroClienteId })
            coreDb.Usuarios.Add(new Usuario { Id = id, Correo = $"u{id}@test.com", Rol = Rol.Estandar, Activada = true });
        coreDb.PermisosConcedidos.Add(new PermisoConcedido { UsuarioId = RepartidorId, Permiso = Permiso.Repartidor, ConcedidoEnUtc = RelojFijo.Ahora });
        await coreDb.SaveChangesAsync();

        return entorno;
    }

    private static async Task<int> CrearAsignado(Entorno entorno, ServicioEnvios servicio)
    {
        var creado = await servicio.CrearAsync(ClienteId, DatosValidos());
        await servicio.AceptarAsync(RepartidorId, creado.Valor);
        return creado.Valor;
    }

    private static string Incorrecto(string correcto) => correcto == "0000" ? "1111" : "0000";

    // RF-ENV-CODIGOS-01
    [Fact]
    public async Task CrearAsync_EnvioNuevo_GeneraDosCodigosDeCuatroDigitosDistintos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var creado = await servicio.CrearAsync(ClienteId, DatosValidos());

        // Assert
        var envio = await entorno.LeerAsync(creado.Valor);
        Assert.Matches("^[0-9]{4}$", envio.CodigoRecogida);
        Assert.Matches("^[0-9]{4}$", envio.CodigoEntrega);
        Assert.NotEqual(envio.CodigoRecogida, envio.CodigoEntrega);
    }

    // RF-ENV-CODIGOS-01
    [Fact]
    public async Task CrearAsync_VariosEnvios_NingunParDeCodigosSeRepite()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();

        // Act
        var ids = new List<int>();
        for (var i = 0; i < 50; i++)
            ids.Add((await servicio.CrearAsync(ClienteId, DatosValidos())).Valor);

        // Assert
        foreach (var id in ids)
        {
            var envio = await entorno.LeerAsync(id);
            Assert.NotEqual(envio.CodigoRecogida, envio.CodigoEntrega);
        }
    }

    // RF-ENV-CODIGOS-02
    [Fact]
    public async Task MarcarRecogidoAsync_CodigoCorrecto_CambiaElEstadoAEnRuta()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);

        // Act
        var resultado = await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(EstadoEnvio.EnRuta, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-ENV-CODIGOS-02
    [Fact]
    public async Task MarcarRecogidoAsync_CodigoIncorrecto_NoCambiaElEstadoYDaElMensaje()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);

        // Act
        var resultado = await servicio.MarcarRecogidoAsync(RepartidorId, id, Incorrecto(envio.CodigoRecogida!));

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeCodigoRecogidaIncorrecto, resultado.Error);
        var despues = await entorno.LeerAsync(id);
        Assert.Equal(EstadoEnvio.Asignado, despues.Estado);
        Assert.Equal(1, despues.IntentosRecogida);
    }

    // RF-ENV-CODIGOS-02
    [Fact]
    public async Task MarcarRecogidoAsync_SinCodigo_SeRechazaYElEstadoNoCambia()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);

        // Act
        var resultado = await servicio.MarcarRecogidoAsync(RepartidorId, id, null);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(EstadoEnvio.Asignado, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-ENV-CODIGOS-02
    [Fact]
    public async Task ConfirmarEntregaAsync_CodigoIncorrecto_NoCambiaElEstadoYDaElMensaje()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Act
        var resultado = await servicio.ConfirmarEntregaAsync(RepartidorId, id, Incorrecto(envio.CodigoEntrega!));

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeCodigoEntregaIncorrecto, resultado.Error);
        Assert.Equal(EstadoEnvio.EnRuta, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-ENV-CODIGOS-02
    [Fact]
    public async Task ConfirmarEntregaAsync_CodigoCorrecto_EntregaYGuardaLaFecha()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Act
        var resultado = await servicio.ConfirmarEntregaAsync(RepartidorId, id, envio.CodigoEntrega);

        // Assert
        Assert.True(resultado.Exito);
        var despues = await entorno.LeerAsync(id);
        Assert.Equal(EstadoEnvio.Entregado, despues.Estado);
        Assert.NotNull(despues.EntregadoEnUtc);
    }

    // RF-ENV-CODIGOS-03
    [Fact]
    public async Task MarcarRecogidoAsync_SextoIntentoConCodigoCorrecto_QuedaBloqueado()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        for (var i = 0; i < CodigosConfirmacion.IntentosMaximos; i++)
            await servicio.MarcarRecogidoAsync(RepartidorId, id, Incorrecto(envio.CodigoRecogida!));

        // Act
        var resultado = await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioEnvios.MensajeDemasiadosIntentos, resultado.Error);
        Assert.Equal(EstadoEnvio.Asignado, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-ENV-CODIGOS-03
    [Fact]
    public async Task MarcarRecogidoAsync_QuintoIntentoConCodigoCorrecto_AunSePermite()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        for (var i = 0; i < CodigosConfirmacion.IntentosMaximos - 1; i++)
            await servicio.MarcarRecogidoAsync(RepartidorId, id, Incorrecto(envio.CodigoRecogida!));

        // Act
        var resultado = await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Assert
        Assert.True(resultado.Exito);
    }

    // RF-ENV-CODIGOS-03
    [Fact]
    public async Task ConfirmarEntregaAsync_BloqueoDeRecogida_NoBloqueaElPasoDeEntrega()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        for (var i = 0; i < CodigosConfirmacion.IntentosMaximos - 1; i++)
            await servicio.MarcarRecogidoAsync(RepartidorId, id, Incorrecto(envio.CodigoRecogida!));
        await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Act
        var resultado = await servicio.ConfirmarEntregaAsync(RepartidorId, id, envio.CodigoEntrega);

        // Assert
        Assert.True(resultado.Exito);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task ListarDeClienteAsync_ClienteDuenio_VeLosDosCodigos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var creado = await servicio.CrearAsync(ClienteId, DatosValidos());
        var envio = await entorno.LeerAsync(creado.Valor);

        // Act
        var lista = await servicio.ListarDeClienteAsync(ClienteId);

        // Assert
        var visto = Assert.Single(lista);
        Assert.Equal(envio.CodigoRecogida, visto.CodigoRecogida);
        Assert.Equal(envio.CodigoEntrega, visto.CodigoEntrega);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task ListarDeClienteAsync_OtroCliente_NoVeLosCodigosDeUnEnvioAjeno()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        await servicio.CrearAsync(ClienteId, DatosValidos());

        // Act
        var lista = await servicio.ListarDeClienteAsync(OtroClienteId);

        // Assert
        Assert.Empty(lista);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task ListarDisponiblesAsync_EnvioPendiente_NoIncluyeLosCodigos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var creado = await servicio.CrearAsync(ClienteId, DatosValidos());
        var envio = await entorno.LeerAsync(creado.Valor);

        // Act
        var resultado = await servicio.ListarDisponiblesAsync(RepartidorId);

        // Assert
        var json = JsonSerializer.Serialize(resultado.Valor);
        Assert.NotEmpty(resultado.Valor!);
        Assert.DoesNotContain("odigo", json);
        Assert.DoesNotContain($"\"{envio.CodigoRecogida}\"", json);
        Assert.DoesNotContain($"\"{envio.CodigoEntrega}\"", json);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task ListarMisEntregasAsync_EnvioAsignado_NoIncluyeLosCodigos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);

        // Act
        var resultado = await servicio.ListarMisEntregasAsync(RepartidorId);

        // Assert
        var json = JsonSerializer.Serialize(resultado.Valor);
        Assert.NotEmpty(resultado.Valor!);
        Assert.DoesNotContain("odigo", json);
        Assert.DoesNotContain($"\"{envio.CodigoRecogida}\"", json);
        Assert.DoesNotContain($"\"{envio.CodigoEntrega}\"", json);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task VerRutaAsync_EnvioAsignado_NoIncluyeLosCodigos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);

        // Act
        var resultado = await servicio.VerRutaAsync(RepartidorId, id);

        // Assert
        Assert.True(resultado.Exito);
        var json = JsonSerializer.Serialize(resultado.Valor);
        Assert.DoesNotContain("odigo", json);
        Assert.DoesNotContain($"\"{envio.CodigoRecogida}\"", json);
        Assert.DoesNotContain($"\"{envio.CodigoEntrega}\"", json);
    }

    // RF-ENV-CODIGOS-04
    [Fact]
    public async Task ConfirmarEntregaAsync_EnvioEnRuta_LaNotificacionNoIncluyeLosCodigos()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var servicio = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, servicio);
        var envio = await entorno.LeerAsync(id);
        await servicio.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);

        // Act
        await servicio.ConfirmarEntregaAsync(RepartidorId, id, envio.CodigoEntrega);

        // Assert
        using var coreDb = new CoreDbContext(entorno.OpcionesCore);
        var notificaciones = await coreDb.Notificaciones.ToListAsync();
        Assert.NotEmpty(notificaciones);
        foreach (var notificacion in notificaciones)
        {
            Assert.DoesNotContain(envio.CodigoRecogida!, notificacion.Mensaje);
            Assert.DoesNotContain(envio.CodigoEntrega!, notificacion.Mensaje);
        }
    }

    // RF-ENV-CODIGOS-03 Hallazgo 1
    [Fact]
    public async Task MarcarRecogidoAsync_DosIntentosIncorrectosAlMismoTiempo_AmbosQuedanContados()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var preparacion = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, preparacion);
        var envio = await entorno.LeerAsync(id);
        var servicioA = entorno.NuevoServicio();
        var servicioB = entorno.NuevoServicio();
        var incorrecto = Incorrecto(envio.CodigoRecogida!);

        // Act
        var resultados = await Task.WhenAll(
            servicioA.MarcarRecogidoAsync(RepartidorId, id, incorrecto),
            servicioB.MarcarRecogidoAsync(RepartidorId, id, incorrecto));

        // Assert
        Assert.All(resultados, r => Assert.False(r.Exito));
        var despues = await entorno.LeerAsync(id);
        Assert.Equal(2, despues.IntentosRecogida);
        Assert.Equal(EstadoEnvio.Asignado, despues.Estado);
    }

    // RF-ENV-CODIGOS-02 Hallazgo 1
    [Fact]
    public async Task MarcarRecogidoAsync_DosPeticionesCorrectasAlMismoTiempo_SoloUnaTieneExito()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var preparacion = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, preparacion);
        var envio = await entorno.LeerAsync(id);
        var servicioA = entorno.NuevoServicio();
        var servicioB = entorno.NuevoServicio();

        // Act
        var resultados = await Task.WhenAll(
            servicioA.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida),
            servicioB.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida));

        // Assert
        Assert.Equal(1, resultados.Count(r => r.Exito));
        Assert.Equal(EstadoEnvio.EnRuta, (await entorno.LeerAsync(id)).Estado);
    }

    // RF-NOT-08 Hallazgo 3
    [Fact]
    public async Task ConfirmarEntregaAsync_FallaLaNotificacion_ElEnvioSeEntregaIgual()
    {
        // Arrange
        var entorno = await CrearEntorno();
        var preparacion = entorno.NuevoServicio();
        var id = await CrearAsignado(entorno, preparacion);
        var envio = await entorno.LeerAsync(id);
        await preparacion.MarcarRecogidoAsync(RepartidorId, id, envio.CodigoRecogida);
        var servicio = entorno.NuevoServicio(new NotificacionesQueFallan());

        // Act
        Despacho.Core.Comun.Resultado? resultado = null;
        var excepcion = await Record.ExceptionAsync(async () => resultado = await servicio.ConfirmarEntregaAsync(RepartidorId, id, envio.CodigoEntrega));

        // Assert
        Assert.Null(excepcion);
        Assert.True(resultado!.Exito);
        Assert.Equal(EstadoEnvio.Entregado, (await entorno.LeerAsync(id)).Estado);
    }
}
