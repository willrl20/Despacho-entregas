using Despacho.Core.Datos;
using Despacho.Core.Permisos;
using Despacho.Core.Correos;
using Despacho.Core.Notificaciones;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Tests.Dobles;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Tests;

public class EstimadorViajeTests
{
    // RF-NEG-02
    [Theory]
    [InlineData(0.5, 5)]
    [InlineData(4.5, 15)]
    [InlineData(10, 25)]
    [InlineData(30, 75)]
    public void Minutos_DistanciaEnKm_DevuelveElTiempoRedondeadoHaciaArribaAMultiplosDeCinco(double distanciaKm, int esperado)
    {
        // Arrange

        // Act
        var minutos = EstimadorViaje.Minutos(distanciaKm);

        // Assert
        Assert.Equal(esperado, minutos);
    }

    // RF-NEG-02
    [Theory]
    [InlineData(0.0, 5)]
    [InlineData(2.0, 5)]
    [InlineData(12.5, 30)]
    [InlineData(12.6, 35)]
    public void Minutos_DistanciaCortaOEnElLimiteDeUnMultiplo_RespetaElMinimoYNoSubeDeMas(double distanciaKm, int esperado)
    {
        // Arrange

        // Act
        var minutos = EstimadorViaje.Minutos(distanciaKm);

        // Assert
        Assert.Equal(esperado, minutos);
    }

    // RF-NEG-02
    [Fact]
    public void Cotizar_DatosValidos_IncluyeLosMinutosEstimadosDeLaDistancia()
    {
        // Arrange
        var coreDb = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var negocioDb = new NegocioDbContext(new DbContextOptionsBuilder<NegocioDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var reloj = new RelojFijo();
        var notificaciones = new ServicioNotificaciones(coreDb, new ColaCorreos(coreDb, reloj), reloj);
        var servicio = new ServicioEnvios(negocioDb, new ServicioPermisos(coreDb, reloj, notificaciones), reloj, notificaciones);
        var datos = new DatosEnvio("Enviar", 18.4861, -69.8571, "Casa azul", 18.4700, -69.8900, "Oficina", "Ana Perez", "809-555-1234", "Documentos", "Pequeno");

        // Act
        var resultado = servicio.Cotizar(datos);

        // Assert
        Assert.True(resultado.Exito);
        Assert.Equal(EstimadorViaje.Minutos(resultado.Valor!.DistanciaKm), resultado.Valor.MinutosEstimados);
        Assert.True(resultado.Valor.MinutosEstimados >= EstimadorViaje.MinimoMinutos);
    }
}
