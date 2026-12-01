using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Envios;

// Muestra por qué estados pasó un envío y, si ya se entregó, su pago.
// Lo ven el cliente dueño, el repartidor asignado y el administrador.
public sealed class ServicioHistorialEnvio : IServicioHistorialEnvio
{
    public const string MensajeNoPuedesVer = "No puedes ver el historial de este envío.";

    private readonly NegocioDbContext _db;

    public ServicioHistorialEnvio(NegocioDbContext db)
    {
        _db = db;
    }

    public async Task<Resultado<HistorialDelEnvio>> VerAsync(int usuarioId, bool esAdministrador, int envioId)
    {
        var envio = await _db.Envios.AsNoTracking()
            .Where(e => e.Id == envioId)
            .Select(e => new { e.ClienteId, e.RepartidorId })
            .FirstOrDefaultAsync();

        if (envio == null || (!esAdministrador && envio.ClienteId != usuarioId && envio.RepartidorId != usuarioId))
            return Resultado<HistorialDelEnvio>.Falla(MensajeNoPuedesVer);

        var registros = await _db.HistorialEstados.AsNoTracking()
            .Where(h => h.EnvioId == envioId)
            .OrderBy(h => h.FechaUtc)
            .ThenBy(h => h.Id)
            .ToListAsync();

        var pasos = registros
            .Select(h => new PasoHistorial(h.EstadoAnterior?.ToString(), h.EstadoNuevo.ToString(), h.FechaUtc))
            .ToList();

        var pago = await _db.Pagos.AsNoTracking()
            .Where(p => p.EnvioId == envioId)
            .Select(p => new { p.Metodo, p.Monto, p.CobradoEnUtc })
            .FirstOrDefaultAsync();

        return Resultado<HistorialDelEnvio>.Ok(new HistorialDelEnvio(
            envioId,
            pasos,
            pago == null ? null : new PagoDelEnvio(pago.Metodo.ToString(), pago.Monto, pago.CobradoEnUtc)));
    }
}
