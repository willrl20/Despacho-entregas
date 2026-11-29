using Despacho.Core.Correos;

namespace Despacho.Core.Tests;

public class PlantillaCorreoTests
{
    private const string EnlaceActivacion = "http://localhost:5173/activar?token=ABC123";

    // RF-CA-02
    [Fact]
    public void Html_EnlaceDeActivacion_CreaElBotonActivarMiCuenta()
    {
        // Arrange
        var cuerpo = $"¡Bienvenido a DashGo!\n\nPara activar tu cuenta abre este enlace: {EnlaceActivacion}\n\nEl enlace vence en 24 horas.";
        // Act
        var html = PlantillaCorreo.Html("Activa tu cuenta", cuerpo);
        // Assert
        Assert.Contains($"href=\"{EnlaceActivacion}\"", html);
        Assert.Contains(">Activar mi cuenta</a>", html);
        Assert.Contains("Para activar tu cuenta abre este enlace.", html);
        Assert.Contains("El enlace vence en 24 horas.", html);
    }

    // RF-CA-02
    [Fact]
    public void Html_OtroEnlace_UsaElBotonAbrirDashGo()
    {
        // Act
        var html = PlantillaCorreo.Html("Aviso", "Revisa tu envío: http://localhost:5173/envios/7");
        // Assert
        Assert.Contains(">Abrir DashGo</a>", html);
    }

    // RF-NOT-12
    [Fact]
    public void Html_TextoConEtiquetas_SeMuestraComoTextoYNoComoHtml()
    {
        // Act
        var html = PlantillaCorreo.Html("Aviso <b>", "Tu paquete <script>alert(1)</script> llegó");
        // Assert
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("Aviso <b>", html);
    }

    // RF-CA-17
    [Fact]
    public void Html_CodigoDeSeisNumeros_SeResalta()
    {
        // Act
        var html = PlantillaCorreo.Html("Código para restablecer tu contraseña", "Tu código es 482913. Vence en 15 minutos.");
        // Assert
        Assert.Matches("<strong[^>]*>482913</strong>", html);
    }

    // RF-NOT-12
    [Fact]
    public void Html_MuestraElLogoAdjuntoPorSuIdentificador()
    {
        // Act
        var html = PlantillaCorreo.Html("Aviso", "Hola");
        // Assert
        Assert.Contains($"src=\"cid:{PlantillaCorreo.IdLogo}\"", html);
    }
}
