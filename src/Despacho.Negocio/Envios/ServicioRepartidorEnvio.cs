using Despacho.Core.Comun;
using Despacho.Core.Datos;
using Despacho.Negocio.Datos;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Envios;

public sealed class ServicioRepartidorEnvio : IServicioRepartidorEnvio
{
    public const string MensajeNoPuedesVer = "No puedes ver el repartidor de este envío.";

    // Mismo prefijo que usa la página "Ser repartidor" al guardar los datos del vehículo.
    public const string PrefijoVehiculo = "Vehículo - ";
    private const string ExtensionVehiculo = ".txt";

    private readonly NegocioDbContext _negocio;
    private readonly CoreDbContext _core;

    public ServicioRepartidorEnvio(NegocioDbContext negocio, CoreDbContext core)
    {
        _negocio = negocio;
        _core = core;
    }

    public async Task<Resultado<RepartidorDelEnvio?>> VerAsync(int clienteId, int envioId)
    {
        var envio = await _negocio.Envios.AsNoTracking().FirstOrDefaultAsync(e => e.Id == envioId);
        if (envio == null || envio.ClienteId != clienteId)
            return Resultado<RepartidorDelEnvio?>.Falla(MensajeNoPuedesVer);

        if (envio.RepartidorId is not int repartidorId || !MuestraRepartidor(envio.Estado))
            return Resultado<RepartidorDelEnvio?>.Ok(null);

        var nombre = await _core.Usuarios
            .Where(u => u.Id == repartidorId)
            .Select(u => u.Nombre)
            .FirstOrDefaultAsync();

        var documentoVehiculo = await _core.Documentos
            .Where(d => d.PropietarioId == repartidorId && !d.Eliminado && d.Nombre.StartsWith(PrefijoVehiculo))
            .OrderByDescending(d => d.SubidoEnUtc)
            .ThenByDescending(d => d.Id)
            .Select(d => d.Nombre)
            .FirstOrDefaultAsync();

        var calificados = _negocio.Envios.AsNoTracking()
            .Where(e => e.RepartidorId == repartidorId && e.Calificacion != null);
        var cantidad = await calificados.CountAsync();
        double? promedio = cantidad == 0
            ? null
            : Math.Round(await calificados.AverageAsync(e => (double)e.Calificacion!.Value), 1);

        return Resultado<RepartidorDelEnvio?>.Ok(new RepartidorDelEnvio(nombre, TextoVehiculo(documentoVehiculo), promedio, cantidad));
    }

    private static bool MuestraRepartidor(EstadoEnvio estado) =>
        estado is EstadoEnvio.Asignado or EstadoEnvio.EnRuta or EstadoEnvio.Entregado;

    private static string? TextoVehiculo(string? nombreDocumento)
    {
        if (nombreDocumento is null)
            return null;

        var texto = nombreDocumento[PrefijoVehiculo.Length..];
        if (texto.EndsWith(ExtensionVehiculo, StringComparison.OrdinalIgnoreCase))
            texto = texto[..^ExtensionVehiculo.Length];

        texto = texto.Trim();
        return texto.Length > 0 ? texto : null;
    }
}
