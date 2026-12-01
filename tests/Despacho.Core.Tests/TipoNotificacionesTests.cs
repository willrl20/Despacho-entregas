using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Tests.Dobles;
using Despacho.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Core.Tests;

public class TipoNotificacionesTests
{
    private static CoreDbContext CrearBase() =>
        new(new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ServicioNotificaciones CrearNotificaciones(CoreDbContext db, RelojFijo reloj) =>
        new(db, new ColaCorreos(db, reloj), reloj);

    private static async Task AgregarUsuariosAsync(CoreDbContext db)
    {
        db.Usuarios.Add(new Usuario { Id = 1, Correo = "admin@test.com", HashContrasena = "hash", Activada = true, Rol = Rol.Administrador });
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "ana@test.com", HashContrasena = "hash", Activada = true, Rol = Rol.Estandar });
        await db.SaveChangesAsync();
    }

    // Entidad Notificacion: tipo
    [Fact]
    public async Task NotificarAsync_ConTipo_GuardaElTipoYLoDevuelveAlListar()
    {
        // Arrange
        using var db = CrearBase();
        var reloj = new RelojFijo();
        await AgregarUsuariosAsync(db);
        var servicio = CrearNotificaciones(db, reloj);
        // Act
        var resultado = await servicio.NotificarAsync(2, "Tu envío fue aceptado", "Mensaje", "EnvioAceptado");
        var lista = await servicio.ListarAsync(2, soloNoLeidas: false);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal("EnvioAceptado", db.Notificaciones.Single().Tipo);
        Assert.Equal("EnvioAceptado", lista.Single().Tipo);
    }

    // Entidad Notificacion: tipo
    [Fact]
    public async Task NotificarAsync_SinTipo_QuedaComoGeneral()
    {
        // Arrange
        using var db = CrearBase();
        await AgregarUsuariosAsync(db);
        // Act
        await CrearNotificaciones(db, new RelojFijo()).NotificarAsync(2, "Título", "Mensaje");
        // Assert
        Assert.Equal(TiposNotificacion.General, db.Notificaciones.Single().Tipo);
    }

    // Entidad Notificacion: tipo
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NotificarAsync_TipoVacio_NoCreaLaNotificacion(string tipo)
    {
        // Arrange
        using var db = CrearBase();
        await AgregarUsuariosAsync(db);
        // Act
        var resultado = await CrearNotificaciones(db, new RelojFijo()).NotificarAsync(2, "Título", "Mensaje", tipo);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Empty(db.Notificaciones);
    }

    // Entidad Notificacion: tipo
    [Fact]
    public async Task NotificarAsync_TipoMuyLargo_NoCreaLaNotificacion()
    {
        // Arrange
        using var db = CrearBase();
        await AgregarUsuariosAsync(db);
        // Act
        var resultado = await CrearNotificaciones(db, new RelojFijo())
            .NotificarAsync(2, "Título", "Mensaje", new string('x', TiposNotificacion.LargoMaximo + 1));
        // Assert
        Assert.False(resultado.Exito);
        Assert.Empty(db.Notificaciones);
    }

    // RF-NOT-01 y RF-NOT-02 con su tipo
    [Fact]
    public async Task Permisos_CrearYAprobar_NotificanConSuTipo()
    {
        // Arrange
        using var db = CrearBase();
        var reloj = new RelojFijo();
        await AgregarUsuariosAsync(db);
        var permisos = new ServicioPermisos(db, reloj, CrearNotificaciones(db, reloj));
        // Act
        var creada = await permisos.CrearAsync(2, "Repartidor");
        await permisos.AprobarAsync(1, creada.Valor);
        // Assert
        Assert.True(creada.Exito);
        Assert.Contains(db.Notificaciones, n => n.DestinatarioId == 1 && n.Tipo == TiposNotificacion.SolicitudCreada);
        Assert.Contains(db.Notificaciones, n => n.DestinatarioId == 2 && n.Tipo == TiposNotificacion.SolicitudAprobada);
    }
}
