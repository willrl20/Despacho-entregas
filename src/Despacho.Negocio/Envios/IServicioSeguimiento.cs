using Despacho.Core.Comun;

namespace Despacho.Negocio.Envios;

public interface IServicioSeguimiento
{
    Task<Resultado> ActualizarUbicacionAsync(int repartidorId, int envioId, double? latitud, double? longitud);
    Task<Resultado<SeguimientoEnvio>> VerSeguimientoAsync(int clienteId, int envioId);
}
