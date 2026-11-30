using Despacho.Core.Comun;

namespace Despacho.Negocio.Direcciones;

public interface IServicioDirecciones
{
    Task<Resultado<DireccionesEnvio>> VerDireccionesAsync(int repartidorId, int envioId);

    Task<Resultado<IReadOnlyList<LugarEncontrado>>> BuscarAsync(string? texto);

    Task<Resultado<string>> ObtenerDireccionDePuntoAsync(string? latitud, string? longitud);
}
