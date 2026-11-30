using System.Globalization;
using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Direcciones;

public sealed class ServicioDirecciones : IServicioDirecciones
{
    private readonly NegocioDbContext _db;
    private readonly IGeocodificador _geocodificador;

    public const string MensajeNoExiste = "El envío no existe.";
    public const string MensajeSinRuta = "No puedes ver la ruta de este envío.";
    public const string MensajeTextoInvalido = "Escribe entre 3 y 200 caracteres para buscar una dirección.";
    public const string MensajeCoordenadasInvalidas = "La latitud (entre -90 y 90) y la longitud (entre -180 y 180) deben ser números válidos.";
    public const int LargoMinimoTexto = 3;
    public const int LargoMaximoTexto = 200;

    public ServicioDirecciones(NegocioDbContext db, IGeocodificador geocodificador)
    {
        _db = db;
        _geocodificador = geocodificador;
    }

    public async Task<Resultado<DireccionesEnvio>> VerDireccionesAsync(int repartidorId, int envioId)
    {
        var envio = await _db.Envios.FirstOrDefaultAsync(e => e.Id == envioId);
        if (envio == null)
            return Resultado<DireccionesEnvio>.Falla(MensajeNoExiste);

        if (envio.RepartidorId != repartidorId
            || (envio.Estado != EstadoEnvio.Asignado && envio.Estado != EstadoEnvio.EnRuta))
            return Resultado<DireccionesEnvio>.Falla(MensajeSinRuta);

        var origen = await _geocodificador.ObtenerDireccionAsync(envio.OrigenLatitud, envio.OrigenLongitud);
        if (!origen.Exito)
            return Resultado<DireccionesEnvio>.Falla(origen.Error!);

        var destino = await _geocodificador.ObtenerDireccionAsync(envio.DestinoLatitud, envio.DestinoLongitud);
        if (!destino.Exito)
            return Resultado<DireccionesEnvio>.Falla(destino.Error!);

        return Resultado<DireccionesEnvio>.Ok(new DireccionesEnvio(origen.Valor!, destino.Valor!));
    }

    public async Task<Resultado<IReadOnlyList<LugarEncontrado>>> BuscarAsync(string? texto)
    {
        var buscado = texto?.Trim() ?? string.Empty;
        if (buscado.Length < LargoMinimoTexto || buscado.Length > LargoMaximoTexto)
            return Resultado<IReadOnlyList<LugarEncontrado>>.Falla(MensajeTextoInvalido);

        return await _geocodificador.BuscarAsync(buscado);
    }

    public async Task<Resultado<string>> ObtenerDireccionDePuntoAsync(string? latitud, string? longitud)
    {
        if (!double.TryParse(latitud, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
            || !double.TryParse(longitud, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng)
            || !double.IsFinite(lat) || !double.IsFinite(lng)
            || lat < -90 || lat > 90 || lng < -180 || lng > 180)
            return Resultado<string>.Falla(MensajeCoordenadasInvalidas);

        return await _geocodificador.ObtenerDireccionAsync(lat, lng);
    }
}
