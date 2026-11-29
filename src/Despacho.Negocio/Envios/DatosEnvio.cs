namespace Despacho.Negocio.Envios;

public sealed record DatosEnvio(
    string? Modalidad,
    double OrigenLatitud,
    double OrigenLongitud,
    string? OrigenReferencia,
    double DestinoLatitud,
    double DestinoLongitud,
    string? DestinoReferencia,
    string? ContactoNombre,
    string? ContactoTelefono,
    string? DescripcionPaquete,
    string? Tamano,
    string? OrigenTipoLugar = null,
    string? OrigenEdificio = null,
    string? OrigenPiso = null,
    string? OrigenApartamento = null,
    string? OrigenIndicaciones = null,
    string? DestinoTipoLugar = null,
    string? DestinoEdificio = null,
    string? DestinoPiso = null,
    string? DestinoApartamento = null,
    string? DestinoIndicaciones = null);
