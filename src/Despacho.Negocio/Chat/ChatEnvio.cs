namespace Despacho.Negocio.Chat;

// Autor es "Cliente" o "Repartidor"; nunca se muestra el correo del otro.
public sealed record MensajeChatVista(int Id, bool EsMio, string Autor, string Texto, DateTime EnviadoEnUtc);

public sealed record ChatEnvio(bool PuedeEscribir, IReadOnlyList<MensajeChatVista> Mensajes);
