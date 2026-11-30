using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Direcciones;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class BusquedaDireccionesTests
{
    private static ServicioDirecciones CrearServicio(IGeocodificador geocodificador)
    {
        var db = new NegocioDbContext(new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return new ServicioDirecciones(db, geocodificador);
    }

    private static Resultado<IReadOnlyList<LugarEncontrado>> Lugares(params LugarEncontrado[] lugares) =>
        Resultado<IReadOnlyList<LugarEncontrado>>.Ok(lugares);

    // RD-07
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ab  ")]
    public async Task BuscarAsync_TextoMuyCorto_SeRechazaSinLlamarAlGeocodificador(string? texto)
    {
        // Arrange
        var geocodificador = new GeocodificadorDoble();
        var servicio = CrearServicio(geocodificador);

        // Act
        var resultado = await servicio.BuscarAsync(texto);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioDirecciones.MensajeTextoInvalido, resultado.Error);
        Assert.Equal(0, geocodificador.Busquedas);
    }

    // RD-07
    [Fact]
    public async Task BuscarAsync_TextoMuyLargo_SeRechazaSinLlamarAlGeocodificador()
    {
        // Arrange
        var geocodificador = new GeocodificadorDoble();
        var servicio = CrearServicio(geocodificador);

        // Act
        var resultado = await servicio.BuscarAsync(new string('a', ServicioDirecciones.LargoMaximoTexto + 1));

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioDirecciones.MensajeTextoInvalido, resultado.Error);
        Assert.Equal(0, geocodificador.Busquedas);
    }

    // RF-NEG-02
    [Fact]
    public async Task BuscarAsync_TextoValido_DevuelveLosLugares()
    {
        // Arrange
        var esperado = new LugarEncontrado("Torre Gaspar Polanco, Avenida Gaspar Polanco, Santo Domingo", 18.4731, -69.9402);
        var geocodificador = new GeocodificadorDoble(_ => Lugares(esperado));
        var servicio = CrearServicio(geocodificador);

        // Act
        var resultado = await servicio.BuscarAsync("  Torre Gaspar Polanco, Avenida Gaspar Polanco ");

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(esperado, Assert.Single(resultado.Valor!));
        Assert.Equal("Torre Gaspar Polanco, Avenida Gaspar Polanco", geocodificador.UltimoTexto);
    }

    // RF-NEG-02
    [Fact]
    public async Task BuscarAsync_SinResultados_DevuelveListaVacia()
    {
        // Arrange
        var servicio = CrearServicio(new GeocodificadorDoble(_ => Lugares()));

        // Act
        var resultado = await servicio.BuscarAsync("direccion que no existe");

        // Assert
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Valor!);
    }

    // RD-07
    [Fact]
    public async Task BuscarAsync_FallaElGeocodificador_DevuelveErrorControlado()
    {
        // Arrange
        var falla = Resultado<IReadOnlyList<LugarEncontrado>>.Falla(GeocodificadorOpenCage.MensajeNoDisponible);
        var servicio = CrearServicio(new GeocodificadorDoble(_ => falla));

        // Act
        var resultado = await servicio.BuscarAsync("Avenida Winston Churchill");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoDisponible, resultado.Error);
    }

    // RF-NEG-02
    [Fact]
    public async Task BuscarAsync_DosBusquedasAlMismoTiempo_CadaUnaRecibeSusPropiosLugares()
    {
        // Arrange
        var geocodificador = new GeocodificadorDoble(texto => Lugares(new LugarEncontrado($"Lugar de {texto}", texto.Length, texto.Length)));
        var servicio = CrearServicio(geocodificador);

        // Act
        var primera = servicio.BuscarAsync("Calle El Conde");
        var segunda = servicio.BuscarAsync("Avenida Lincoln");
        await Task.WhenAll(primera, segunda);

        // Assert
        Assert.Equal("Lugar de Calle El Conde", Assert.Single((await primera).Valor!).Direccion);
        Assert.Equal("Lugar de Avenida Lincoln", Assert.Single((await segunda).Valor!).Direccion);
    }

    // RF-NEG-02
    [Fact]
    public async Task ObtenerDireccionDePuntoAsync_CoordenadasValidas_DevuelveLaDireccion()
    {
        // Arrange
        var geocodificador = new GeocodificadorDoble(direccion: Resultado<string>.Ok("Calle 1A, Santo Domingo Este"));
        var servicio = CrearServicio(geocodificador);

        // Act
        var resultado = await servicio.ObtenerDireccionDePuntoAsync("18.4861", "-69.8571");

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal("Calle 1A, Santo Domingo Este", resultado.Valor);
        Assert.Equal(18.4861, geocodificador.UltimaLatitud);
    }

    // RD-07
    [Theory]
    [InlineData("abc", "-69.8")]
    [InlineData("18.4", "")]
    [InlineData(null, null)]
    [InlineData("91", "-69.8")]
    [InlineData("18.4", "181")]
    [InlineData("NaN", "-69.8")]
    public async Task ObtenerDireccionDePuntoAsync_CoordenadasInvalidas_SeRechazan(string? latitud, string? longitud)
    {
        // Arrange
        var servicio = CrearServicio(new GeocodificadorDoble());

        // Act
        var resultado = await servicio.ObtenerDireccionDePuntoAsync(latitud, longitud);

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(ServicioDirecciones.MensajeCoordenadasInvalidas, resultado.Error);
    }

    // RD-07
    [Fact]
    public async Task ObtenerDireccionDePuntoAsync_FallaElGeocodificador_DevuelveErrorControlado()
    {
        // Arrange
        var servicio = CrearServicio(new GeocodificadorDoble(direccion: Resultado<string>.Falla(GeocodificadorOpenCage.MensajeNoConfigurado)));

        // Act
        var resultado = await servicio.ObtenerDireccionDePuntoAsync("18.4861", "-69.8571");

        // Assert
        Assert.False(resultado.Exito);
        Assert.Equal(GeocodificadorOpenCage.MensajeNoConfigurado, resultado.Error);
    }
}
