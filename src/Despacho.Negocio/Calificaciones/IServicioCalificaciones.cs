using Despacho.Core.Comun;

namespace Despacho.Negocio.Calificaciones;

public interface IServicioCalificaciones
{
    Task<Resultado> CalificarAsync(int clienteId, int envioId, int? estrellas, string? comentario);

    Task<Resultado<ResumenCalificaciones>> ResumenDeRepartidorAsync(int repartidorId);
}
