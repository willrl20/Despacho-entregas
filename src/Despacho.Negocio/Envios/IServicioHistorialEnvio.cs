using Despacho.Core.Comun;

namespace Despacho.Negocio.Envios;

public interface IServicioHistorialEnvio
{
    Task<Resultado<HistorialDelEnvio>> VerAsync(int usuarioId, bool esAdministrador, int envioId);
}
