using Despacho.Core.Comun;

namespace Despacho.Negocio.Chat;

public interface IServicioChat
{
    /// <summary>Mensajes del envío. Con <paramref name="despuesDeId"/>, solo los que llegaron después de ese.</summary>
    Task<Resultado<ChatEnvio>> VerAsync(int usuarioId, int envioId, int? despuesDeId);

    /// <summary>Guarda un mensaje del cliente o del repartidor asignado. Devuelve el mensaje guardado.</summary>
    Task<Resultado<MensajeChatVista>> EnviarAsync(int usuarioId, int envioId, string? texto);
}
