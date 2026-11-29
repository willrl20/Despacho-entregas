using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using Despacho.Api.Seguridad;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Despacho.Core.Tests;

public class LimitesPeticionesTests
{
    private static HttpContext Peticion(string ip)
    {
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return http;
    }

    private static int AceptadasSeguidas(PartitionedRateLimiter<HttpContext> limitador, string ip, int intentos)
    {
        var aceptadas = 0;
        for (var i = 0; i < intentos; i++)
        {
            using var permiso = limitador.AttemptAcquire(Peticion(ip));
            if (permiso.IsAcquired)
                aceptadas++;
        }
        return aceptadas;
    }

    // SEG-01
    [Fact]
    public void Cuenta_MismaIp_AceptaHastaElLimiteYRechazaLaSiguiente()
    {
        // Arrange
        using var limitador = PartitionedRateLimiter.Create<HttpContext, string>(LimitesPeticiones.Cuenta);
        // Act
        var aceptadas = AceptadasSeguidas(limitador, "200.1.1.1", LimitesPeticiones.LimiteCuenta + 5);
        // Assert
        Assert.Equal(LimitesPeticiones.LimiteCuenta, aceptadas);
    }

    // SEG-01
    [Fact]
    public void Cuenta_OtraIp_TieneSuPropioLimite()
    {
        // Arrange
        using var limitador = PartitionedRateLimiter.Create<HttpContext, string>(LimitesPeticiones.Cuenta);
        AceptadasSeguidas(limitador, "200.1.1.1", LimitesPeticiones.LimiteCuenta + 1);
        // Act
        using var permiso = limitador.AttemptAcquire(Peticion("200.2.2.2"));
        // Assert
        Assert.True(permiso.IsAcquired);
    }

    // SEG-01
    [Fact]
    public void ApisExternas_MismaIp_AceptaHastaElLimite()
    {
        // Arrange
        using var limitador = PartitionedRateLimiter.Create<HttpContext, string>(LimitesPeticiones.ApisExternas);
        // Act
        var aceptadas = AceptadasSeguidas(limitador, "200.1.1.1", LimitesPeticiones.LimiteApisExternas + 5);
        // Assert
        Assert.Equal(LimitesPeticiones.LimiteApisExternas, aceptadas);
    }

    // SEG-01
    [Fact]
    public void General_MismaIp_AceptaHastaElLimite()
    {
        // Arrange
        using var limitador = PartitionedRateLimiter.Create<HttpContext, string>(LimitesPeticiones.General);
        // Act
        var aceptadas = AceptadasSeguidas(limitador, "200.1.1.1", LimitesPeticiones.LimiteGeneral + 5);
        // Assert
        Assert.Equal(LimitesPeticiones.LimiteGeneral, aceptadas);
    }

    // SEG-01
    [Fact]
    public void ClaveCliente_IpV4EscritaComoIpV6_EsLaMismaClave()
    {
        // Arrange
        var comoV6 = Peticion("::ffff:200.1.1.1");
        var comoV4 = Peticion("200.1.1.1");
        // Act
        var claveV6 = LimitesPeticiones.ClaveCliente(comoV6);
        var claveV4 = LimitesPeticiones.ClaveCliente(comoV4);
        // Assert
        Assert.Equal(claveV4, claveV6);
    }

    // SEG-01
    [Fact]
    public async Task AlRechazarAsync_Responde429ConMensajeYTiempoDeEspera()
    {
        // Arrange
        using var limitador = PartitionedRateLimiter.Create<HttpContext, string>(LimitesPeticiones.Cuenta);
        AceptadasSeguidas(limitador, "200.1.1.1", LimitesPeticiones.LimiteCuenta);
        var http = Peticion("200.1.1.1");
        http.Response.Body = new MemoryStream();
        using var rechazo = limitador.AttemptAcquire(http);
        Assert.False(rechazo.IsAcquired);
        // Act
        await LimitesPeticiones.AlRechazarAsync(new OnRejectedContext { HttpContext = http, Lease = rechazo }, CancellationToken.None);
        // Assert
        Assert.Equal(StatusCodes.Status429TooManyRequests, http.Response.StatusCode);
        Assert.True(int.Parse(http.Response.Headers.RetryAfter.ToString()) > 0);
        http.Response.Body.Position = 0;
        using var cuerpo = await JsonDocument.ParseAsync(http.Response.Body);
        Assert.Equal(LimitesPeticiones.MensajeDemasiadas, cuerpo.RootElement.GetProperty("error").GetString());
    }

    private static async Task<string?> IpDespuesDeProxies(string ipConexion, string xForwardedFor)
    {
        var opciones = new ForwardedHeadersOptions();
        LimitesPeticiones.ConfigurarProxies(opciones);
        string? vista = null;
        var middleware = new ForwardedHeadersMiddleware(
            contexto =>
            {
                vista = LimitesPeticiones.ClaveCliente(contexto);
                return Task.CompletedTask;
            },
            NullLoggerFactory.Instance,
            Options.Create(opciones));
        var http = Peticion(ipConexion);
        http.Request.Headers["X-Forwarded-For"] = xForwardedFor;
        await middleware.Invoke(http);
        return vista;
    }

    // SEG-01
    [Fact]
    public async Task ConfigurarProxies_DesdeElProxyLocal_UsaLaIpRealDelCliente()
    {
        // Act
        var ip = await IpDespuesDeProxies("172.17.0.1", "200.1.1.1");
        // Assert
        Assert.Equal("200.1.1.1", ip);
    }

    // SEG-01
    [Fact]
    public async Task ConfigurarProxies_TunelYViteEnCadena_UsaLaIpRealDelCliente()
    {
        // Act
        var ip = await IpDespuesDeProxies("172.17.0.1", "200.1.1.1, 127.0.0.1");
        // Assert
        Assert.Equal("200.1.1.1", ip);
    }

    // SEG-01
    [Fact]
    public async Task ConfigurarProxies_DesdeInternet_IgnoraLaCabeceraParaNoEsquivarElLimite()
    {
        // Act
        var ip = await IpDespuesDeProxies("200.9.9.9", "1.2.3.4");
        // Assert
        Assert.Equal("200.9.9.9", ip);
    }
}
