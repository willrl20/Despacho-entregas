using System.Text.RegularExpressions;
using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Seguridad;
using Despacho.Core.Sesiones;
using Despacho.Core.Tests.Dobles;
using Despacho.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Core.Tests;

public class HuellaTokensTests
{
    private const string Correo = "ana@test.com";
    private const string Contrasena = "ClaveSegura2026";

    private static CoreDbContext NuevaBase() =>
        new(new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<ServicioSesion> CrearSesionConUsuarioAsync(CoreDbContext db)
    {
        var hasher = new HasherContrasenas();
        db.Usuarios.Add(new Usuario { Correo = Correo, HashContrasena = hasher.Hashear(Contrasena), Activada = true, Rol = Rol.Estandar });
        await db.SaveChangesAsync();
        return new ServicioSesion(db, hasher, new GeneradorTokens(), new RelojFijo());
    }

    private static ServicioRegistro CrearRegistro(CoreDbContext db)
    {
        var reloj = new RelojFijo();
        return new ServicioRegistro(db, new ValidadorContrasena(), new HasherContrasenas(), new GeneradorTokens(), reloj,
            new ColaCorreos(db, reloj), new OpcionesActivacion { UrlBase = "http://localhost:5173/activar" });
    }

    private static string TokenDelCorreo(CoreDbContext db)
    {
        var cuerpo = db.CorreosEnCola.Single().Cuerpo;
        return Regex.Match(cuerpo, "token=([0-9A-F]+)").Groups[1].Value;
    }

    // SEG-02
    [Fact]
    public async Task IniciarAsync_GuardaSoloLaHuellaDelTokenDeSesion()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = await CrearSesionConUsuarioAsync(db);
        // Act
        var resultado = await servicio.IniciarAsync(Correo, Contrasena);
        // Assert
        Assert.True(resultado.Exito);
        var guardado = db.Sesiones.Single().Token;
        Assert.NotEqual(resultado.Valor, guardado);
        Assert.Equal(HuellaToken.Calcular(resultado.Valor!), guardado);
    }

    // SEG-02
    [Fact]
    public async Task ObtenerUsuarioAsync_ConElTokenOriginal_EncuentraAlUsuario()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = await CrearSesionConUsuarioAsync(db);
        var token = (await servicio.IniciarAsync(Correo, Contrasena)).Valor;
        // Act
        var usuario = await servicio.ObtenerUsuarioAsync(token);
        // Assert
        Assert.NotNull(usuario);
        Assert.Equal(Correo, usuario.Correo);
    }

    // SEG-02
    [Fact]
    public async Task ObtenerUsuarioAsync_ConLaHuellaCopiadaDeLaBase_NoEntra()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = await CrearSesionConUsuarioAsync(db);
        await servicio.IniciarAsync(Correo, Contrasena);
        var copiadoDeLaBase = db.Sesiones.Single().Token;
        // Act
        var usuario = await servicio.ObtenerUsuarioAsync(copiadoDeLaBase);
        // Assert
        Assert.Null(usuario);
    }

    // SEG-02
    [Fact]
    public async Task CerrarAsync_ConElTokenOriginal_RevocaLaSesion()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = await CrearSesionConUsuarioAsync(db);
        var token = (await servicio.IniciarAsync(Correo, Contrasena)).Valor;
        // Act
        await servicio.CerrarAsync(token);
        // Assert
        Assert.True(db.Sesiones.Single().Revocada);
        Assert.Null(await servicio.ObtenerUsuarioAsync(token));
    }

    // SEG-02
    [Fact]
    public async Task RegistrarAsync_GuardaSoloLaHuellaDelTokenDeActivacion()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = CrearRegistro(db);
        // Act
        var resultado = await servicio.RegistrarAsync("Ana Pérez", Correo, Contrasena);
        // Assert
        Assert.True(resultado.Exito);
        var token = TokenDelCorreo(db);
        Assert.NotEmpty(token);
        var guardado = db.TokensActivacion.Single().Token;
        Assert.NotEqual(token, guardado);
        Assert.Equal(HuellaToken.Calcular(token), guardado);
    }

    // SEG-02
    [Fact]
    public async Task ActivarAsync_ConElTokenDelCorreo_ActivaLaCuenta()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = CrearRegistro(db);
        await servicio.RegistrarAsync("Ana Pérez", Correo, Contrasena);
        var token = TokenDelCorreo(db);
        // Act
        var resultado = await servicio.ActivarAsync(token);
        // Assert
        Assert.True(resultado.Exito);
        Assert.True(db.Usuarios.Single().Activada);
    }

    // SEG-02
    [Fact]
    public async Task ActivarAsync_ConLaHuellaCopiadaDeLaBase_NoActiva()
    {
        // Arrange
        using var db = NuevaBase();
        var servicio = CrearRegistro(db);
        await servicio.RegistrarAsync("Ana Pérez", Correo, Contrasena);
        var copiadoDeLaBase = db.TokensActivacion.Single().Token;
        // Act
        var resultado = await servicio.ActivarAsync(copiadoDeLaBase);
        // Assert
        Assert.False(resultado.Exito);
        Assert.False(db.Usuarios.Single().Activada);
    }
}
