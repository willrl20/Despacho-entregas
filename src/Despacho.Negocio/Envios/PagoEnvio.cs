namespace Despacho.Negocio.Envios;

// El cobro de un envío. Se registra en el momento en que el repartidor confirma la entrega,
// con el método que eligió el cliente y el costo del envío.
public class PagoEnvio
{
    public int Id { get; set; }
    public int EnvioId { get; set; }
    public MetodoPago Metodo { get; set; }
    public decimal Monto { get; set; }
    public int RepartidorId { get; set; }
    public DateTime CobradoEnUtc { get; set; }
}
