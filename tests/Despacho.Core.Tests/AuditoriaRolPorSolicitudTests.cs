using Despacho.Core.Auditoria;
using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Core.Tests.Dobles;
using Despacho.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Core.Tests;

// Corrección de la Asignación 4: aprobar el permiso Administrador cambia el rol y debe auditarse como CambiarRol.
public class AuditoriaRolPorSolicitudTests
{
    private const int AdministradorId = 1;
    private const int SolicitanteId = 2;

    private static async Task<(CoreDbContext Db, ServicioPermisos Permisos)> CrearAsync()
    {
        var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Usuarios.Add(new Usuario { Id = AdministradorId, Correo = "a1@test.com", HashContrasena = "hash", Activada = true, Rol = Rol.Administrador });
        db.Usuarios.Add(new Usuario { Id = SolicitanteId, Correo = "r@test.com", HashContrasena = "hash", Activada = true, Rol = Rol.Estandar });
        await db.SaveChangesAsync();
        var reloj = new RelojFijo();
        var notificaciones = new ServicioNotificaciones(db, new ColaCorreos(db, reloj), reloj);
        return (db, new ServicioPermisos(db, reloj, notificaciones));
    }

    // RF-AUD-04
    [Fact]
    public async Task AprobarAsync_PermisoAdministrador_AuditaElCambioDeRol()
    {
        // Arrange
        var (db, permisos) = await CrearAsync();
        var solicitud = await permisos.CrearAsync(SolicitanteId, "Administrador");
        // Act
        var resultado = await permisos.AprobarAsync(AdministradorId, solicitud.Valor);
        // Assert
        Assert.True(resultado.Exito);
        var registro = Assert.Single(db.RegistrosAuditoria, r => r.Accion == AccionesAuditoria.CambiarRol);
        Assert.Equal(AdministradorId, registro.UsuarioId);
        Assert.Equal(EntidadesAuditoria.Usuario, registro.Entidad);
        Assert.Equal(SolicitanteId, registro.EntidadId);
        Assert.Equal("Estandar", registro.ValorAnterior);
        Assert.Equal("Administrador", registro.ValorNuevo);
        Assert.Equal(RelojFijo.Ahora, registro.FechaUtc);
        Assert.Contains(db.RegistrosAuditoria, r => r.Accion == AccionesAuditoria.AprobarSolicitud);
    }

    // RF-AUD-04
    [Fact]
    public async Task AprobarAsync_PermisoRepartidor_NoRegistraCambioDeRol()
    {
        // Arrange
        var (db, permisos) = await CrearAsync();
        var solicitud = await permisos.CrearAsync(SolicitanteId, "Repartidor");
        // Act
        var resultado = await permisos.AprobarAsync(AdministradorId, solicitud.Valor);
        // Assert
        Assert.True(resultado.Exito);
        Assert.DoesNotContain(db.RegistrosAuditoria, r => r.Accion == AccionesAuditoria.CambiarRol);
        Assert.Contains(db.RegistrosAuditoria, r => r.Accion == AccionesAuditoria.AprobarSolicitud);
    }
}
