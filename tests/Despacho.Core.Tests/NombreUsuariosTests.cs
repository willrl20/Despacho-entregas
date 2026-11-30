using Despacho.Core.Correos;
using Despacho.Core.Datos;
using Despacho.Core.Seguridad;
using Despacho.Core.Sesiones;
using Despacho.Core.Tests.Dobles;
using Despacho.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Core.Tests;

public class NombreUsuariosTests
{
    private const string Correo = "ana@test.com";
    private const string Contrasena = "ClaveSegura2026";

    private static CoreDbContext NuevaBase() =>
        new(new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ServicioRegistro CrearRegistro(CoreDbContext db)
    {
        var reloj = new RelojFijo();
        return new ServicioRegistro(db, new ValidadorContrasena(), new HasherContrasenas(), new GeneradorTokens(), reloj,
            new ColaCorreos(db, reloj), new OpcionesActivacion { UrlBase = "http://localhost:5173/activar" });
    }

    private static async Task<int> CrearUsuarioAsync(CoreDbContext db, string? nombre = null)
    {
        var usuario = new Usuario { Correo = Correo, Nombre = nombre, HashContrasena = "x", Activada = true };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario.Id;
    }

    // RF-NOMBRE-01
    [Theory]
    [InlineData("  Ana   María  Pérez ", "Ana María Pérez")]
    [InlineData("José O'Neil-Báez", "José O'Neil-Báez")]
    [InlineData("Lu", "Lu")]
    public void Normalizar_NombreValido_DevuelveElNombreLimpio(string entrada, string esperado)
    {
        // Act
        var resultado = NombreUsuario.Normalizar(entrada);
        // Assert
        Assert.Equal(esperado, resultado);
    }

    // RF-NOMBRE-01
    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("A")]
    [InlineData("Ana123")]
    [InlineData("<script>")]
    [InlineData("-Ana")]
    public void Normalizar_NombreInvalido_DevuelveNull(string? entrada)
    {
        // Act
        var resultado = NombreUsuario.Normalizar(entrada);
        // Assert
        Assert.Null(resultado);
    }

    // RF-NOMBRE-01
    [Fact]
    public void Normalizar_MasDeSesentaLetras_DevuelveNull()
    {
        // Act
        var resultado = NombreUsuario.Normalizar(new string('a', NombreUsuario.LargoMaximo + 1));
        // Assert
        Assert.Null(resultado);
    }

    // RF-NOMBRE-02
    [Fact]
    public async Task RegistrarAsync_ConNombre_GuardaElNombreLimpio()
    {
        // Arrange
        using var db = NuevaBase();
        // Act
        var resultado = await CrearRegistro(db).RegistrarAsync("  Ana   Pérez ", Correo, Contrasena);
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal("Ana Pérez", db.Usuarios.Single().Nombre);
    }

    // RF-NOMBRE-02
    [Fact]
    public async Task RegistrarAsync_SinNombre_NoCreaLaCuenta()
    {
        // Arrange
        using var db = NuevaBase();
        // Act
        var resultado = await CrearRegistro(db).RegistrarAsync("  ", Correo, Contrasena);
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(NombreUsuario.MensajeInvalido, resultado.Error);
        Assert.Empty(db.Usuarios);
        Assert.Empty(db.CorreosEnCola);
    }

    // RF-NOMBRE-03
    [Fact]
    public async Task CambiarNombreAsync_NombreValido_LoGuardaYLoDevuelve()
    {
        // Arrange
        using var db = NuevaBase();
        var id = await CrearUsuarioAsync(db);
        // Act
        var resultado = await new ServicioPerfil(db).CambiarNombreAsync(id, " Carlos  Gómez ");
        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal("Carlos Gómez", resultado.Valor);
        Assert.Equal("Carlos Gómez", db.Usuarios.Single().Nombre);
    }

    // RF-NOMBRE-03
    [Fact]
    public async Task CambiarNombreAsync_NombreInvalido_NoCambiaElNombre()
    {
        // Arrange
        using var db = NuevaBase();
        var id = await CrearUsuarioAsync(db, "Ana Pérez");
        // Act
        var resultado = await new ServicioPerfil(db).CambiarNombreAsync(id, "x");
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(NombreUsuario.MensajeInvalido, resultado.Error);
        Assert.Equal("Ana Pérez", db.Usuarios.Single().Nombre);
    }

    // RF-NOMBRE-03
    [Fact]
    public async Task CambiarNombreAsync_CuentaQueNoExiste_Falla()
    {
        // Arrange
        using var db = NuevaBase();
        // Act
        var resultado = await new ServicioPerfil(db).CambiarNombreAsync(404, "Ana Pérez");
        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioPerfil.MensajeCuentaNoEncontrada, resultado.Error);
    }

    // RF-NOMBRE-04
    [Fact]
    public async Task ObtenerUsuarioAsync_IncluyeElNombreDeLaCuenta()
    {
        // Arrange
        using var db = NuevaBase();
        var hasher = new HasherContrasenas();
        db.Usuarios.Add(new Usuario { Correo = Correo, Nombre = "Ana Pérez", HashContrasena = hasher.Hashear(Contrasena), Activada = true });
        await db.SaveChangesAsync();
        var sesion = new ServicioSesion(db, hasher, new GeneradorTokens(), new RelojFijo());
        var token = (await sesion.IniciarAsync(Correo, Contrasena)).Valor;
        // Act
        var usuario = await sesion.ObtenerUsuarioAsync(token);
        // Assert
        Assert.NotNull(usuario);
        Assert.Equal("Ana Pérez", usuario.Nombre);
    }
}
