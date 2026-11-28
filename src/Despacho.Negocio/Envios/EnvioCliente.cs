namespace Despacho.Negocio.Envios;

public sealed record EnvioCliente(int Id, string Modalidad, string Estado, string DescripcionPaquete, string Tamano, double DistanciaKm, decimal Costo, int? RepartidorId, DateTime CreadoEnUtc, int MinutosEstimados, string? CodigoRecogida, string? CodigoEntrega);
