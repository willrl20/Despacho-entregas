namespace Despacho.Negocio.Envios;

// Lo que el cliente ve de quien lleva su envío. Nombre y Vehiculo pueden faltar en cuentas antiguas.
public sealed record RepartidorDelEnvio(string? Nombre, string? Vehiculo);
