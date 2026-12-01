namespace Despacho.Negocio.Envios;

public sealed record PasoHistorial(string? EstadoAnterior, string EstadoNuevo, DateTime FechaUtc);

public sealed record PagoDelEnvio(string Metodo, decimal Monto, DateTime CobradoEnUtc);

// Pago es null mientras el envío no se haya entregado.
public sealed record HistorialDelEnvio(int EnvioId, IReadOnlyList<PasoHistorial> Pasos, PagoDelEnvio? Pago);
