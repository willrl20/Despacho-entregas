namespace Despacho.Negocio.Envios;

public class Envio
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public int? RepartidorId { get; set; }
    public EstadoEnvio Estado { get; private set; } = EstadoEnvio.Pendiente;
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? EntregadoEnUtc { get; set; }
    public ModalidadEnvio Modalidad { get; set; }
    public double OrigenLatitud { get; set; }
    public double OrigenLongitud { get; set; }
    public string? OrigenReferencia { get; set; }
    public TipoLugar OrigenTipoLugar { get; set; } = TipoLugar.Otro;
    public string? OrigenEdificio { get; set; }
    public string? OrigenPiso { get; set; }
    public string? OrigenApartamento { get; set; }
    public string? OrigenIndicaciones { get; set; }
    public double DestinoLatitud { get; set; }
    public double DestinoLongitud { get; set; }
    public string? DestinoReferencia { get; set; }
    public TipoLugar DestinoTipoLugar { get; set; } = TipoLugar.Otro;
    public string? DestinoEdificio { get; set; }
    public string? DestinoPiso { get; set; }
    public string? DestinoApartamento { get; set; }
    public string? DestinoIndicaciones { get; set; }
    public string ContactoNombre { get; set; } = string.Empty;
    public string ContactoTelefono { get; set; } = string.Empty;
    public string DescripcionPaquete { get; set; } = string.Empty;
    public TamanoPaquete Tamano { get; set; }
    public double DistanciaKm { get; set; }
    public decimal Costo { get; set; }
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;
    public string? CodigoRecogida { get; set; }
    public string? CodigoEntrega { get; set; }
    public int IntentosRecogida { get; set; }
    public int IntentosEntrega { get; set; }
    public double? UbicacionLatitud { get; set; }
    public double? UbicacionLongitud { get; set; }
    public DateTime? UbicacionActualizadaEnUtc { get; set; }
    public int? Calificacion { get; set; }
    public string? ComentarioCalificacion { get; set; }
    public DateTime? CalificadoEnUtc { get; set; }

    public bool CambiarEstado(EstadoEnvio nuevo)
    {
        if (!MaquinaEstadosEnvio.PuedeCambiar(Estado, nuevo))
            return false;

        Estado = nuevo;
        return true;
    }
}
