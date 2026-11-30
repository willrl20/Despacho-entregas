using Despacho.Core.Comun;

namespace Despacho.Negocio.Envios;

public interface IServicioRepartidorEnvio
{
    // null cuando el envío todavía no tiene repartidor o ya no está activo (por ejemplo, cancelado).
    Task<Resultado<RepartidorDelEnvio?>> VerAsync(int clienteId, int envioId);
}
