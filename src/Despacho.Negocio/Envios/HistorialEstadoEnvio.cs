namespace Despacho.Negocio.Envios;

// Cada cambio de estado de un envío: de qué estado a cuál, quién lo hizo y cuándo.
// Lo crea Envio.CambiarEstado, el único punto donde cambia el estado (RD-04).
public class HistorialEstadoEnvio
{
    public int Id { get; set; }
    public int EnvioId { get; set; }

    // null en el primer registro: el envío acaba de crearse.
    public EstadoEnvio? EstadoAnterior { get; set; }
    public EstadoEnvio EstadoNuevo { get; set; }

    // Quién provocó el cambio (cliente, repartidor o administrador).
    public int? UsuarioId { get; set; }
    public DateTime FechaUtc { get; set; }
}
