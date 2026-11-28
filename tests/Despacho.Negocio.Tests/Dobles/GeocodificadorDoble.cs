using Despacho.Core.Comun;
using Despacho.Negocio.Direcciones;

namespace Despacho.Negocio.Tests.Dobles;

public sealed class GeocodificadorDoble : IGeocodificador
{
    private readonly Func<string, Resultado<IReadOnlyList<LugarEncontrado>>> _buscar;
    private readonly Resultado<string> _direccion;

    public GeocodificadorDoble(
        Func<string, Resultado<IReadOnlyList<LugarEncontrado>>>? buscar = null,
        Resultado<string>? direccion = null)
    {
        _buscar = buscar ?? (_ => Resultado<IReadOnlyList<LugarEncontrado>>.Ok(new List<LugarEncontrado>()));
        _direccion = direccion ?? Resultado<string>.Ok("Calle de prueba 1, Santo Domingo");
    }

    public int Busquedas { get; private set; }
    public string? UltimoTexto { get; private set; }
    public double? UltimaLatitud { get; private set; }

    public Task<Resultado<string>> ObtenerDireccionAsync(double latitud, double longitud)
    {
        UltimaLatitud = latitud;
        return Task.FromResult(_direccion);
    }

    public async Task<Resultado<IReadOnlyList<LugarEncontrado>>> BuscarAsync(string texto)
    {
        Busquedas++;
        UltimoTexto = texto;
        await Task.Yield();
        return _buscar(texto);
    }
}
