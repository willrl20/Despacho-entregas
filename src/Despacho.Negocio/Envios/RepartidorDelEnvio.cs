namespace Despacho.Negocio.Envios;

// Lo que el cliente ve de quien lleva su envío. Nombre y Vehiculo pueden faltar en cuentas antiguas.
// Promedio es null mientras el repartidor no tenga calificaciones.
public sealed record RepartidorDelEnvio(string? Nombre, string? Vehiculo, double? Promedio, int Calificaciones);
