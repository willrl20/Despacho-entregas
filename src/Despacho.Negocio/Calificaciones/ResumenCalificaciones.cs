namespace Despacho.Negocio.Calificaciones;

public sealed record CalificacionRecibida(int EnvioId, int Estrellas, string? Comentario, DateTime CalificadoEnUtc);

// Promedio es null mientras el repartidor no tenga ninguna calificación.
public sealed record ResumenCalificaciones(double? Promedio, int Cantidad, IReadOnlyList<CalificacionRecibida> Recientes);
