using Despacho.Core.Comun;

namespace Despacho.Core.Usuarios;

public interface IServicioPerfil
{
    // Devuelve el nombre ya limpio, tal como quedó guardado.
    Task<Resultado<string>> CambiarNombreAsync(int usuarioId, string? nombre);
}
