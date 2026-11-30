using Despacho.Core.Comun;

namespace Despacho.Negocio.Navegacion;

public interface IPlanificadorRutas
{
    Task<Resultado<RutaNavegacion>> CalcularAsync(double latitudOrigen, double longitudOrigen, double latitudDestino, double longitudDestino);
}
