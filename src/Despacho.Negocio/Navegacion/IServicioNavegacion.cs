using Despacho.Core.Comun;

namespace Despacho.Negocio.Navegacion;

public interface IServicioNavegacion
{
    Task<Resultado<NavegacionEnvio>> CalcularAsync(int repartidorId, int envioId, double? latitud, double? longitud);
}
