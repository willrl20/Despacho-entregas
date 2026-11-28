namespace Despacho.Negocio.Envios;

public static class EstimadorViaje
{
    public const double VelocidadPromedioKmPorHora = 25;
    public const int MinutosPorHora = 60;
    public const int PasoMinutos = 5;
    public const int MinimoMinutos = 5;

    private const int DecimalesDeRedondeo = 6;

    public static int Minutos(double distanciaKm)
    {
        var minutosExactos = Math.Round(distanciaKm * MinutosPorHora / VelocidadPromedioKmPorHora, DecimalesDeRedondeo);
        var minutos = (int)(Math.Ceiling(minutosExactos / PasoMinutos) * PasoMinutos);
        return Math.Max(minutos, MinimoMinutos);
    }
}
