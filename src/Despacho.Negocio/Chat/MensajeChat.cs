namespace Despacho.Negocio.Chat;

// Un mensaje del chat de un envío, escrito por el cliente o por el repartidor asignado.
public class MensajeChat
{
    public int Id { get; set; }
    public int EnvioId { get; set; }
    public int AutorId { get; set; }
    public string Texto { get; set; } = string.Empty;
    public DateTime EnviadoEnUtc { get; set; }
}
