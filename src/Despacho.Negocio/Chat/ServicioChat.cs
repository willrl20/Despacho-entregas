using Despacho.Core.Comun;
using Despacho.Negocio.Datos;
using Despacho.Negocio.Envios;
using Microsoft.EntityFrameworkCore;

namespace Despacho.Negocio.Chat;

public sealed class ServicioChat : IServicioChat
{
    public const int LargoMaximo = 500;
    public const int MensajesMaximos = 200;

    public const string MensajeNoEsTuEnvio = "No participas en este envío.";
    public const string MensajeSinRepartidor = "El chat se abre cuando un repartidor acepta el envío.";
    public const string MensajeCerrado = "El envío terminó. El chat queda solo para leer.";
    public const string MensajeVacio = "Escribe un mensaje.";
    public const string MensajeLargo = "El mensaje no puede pasar de 500 caracteres.";

    public const string AutorCliente = "Cliente";
    public const string AutorRepartidor = "Repartidor";

    private readonly NegocioDbContext _db;
    private readonly IReloj _reloj;

    public ServicioChat(NegocioDbContext db, IReloj reloj)
    {
        _db = db;
        _reloj = reloj;
    }

    public async Task<Resultado<ChatEnvio>> VerAsync(int usuarioId, int envioId, int? despuesDeId)
    {
        var envio = await _db.Envios.AsNoTracking().FirstOrDefaultAsync(e => e.Id == envioId);
        var acceso = Acceso(envio, usuarioId);
        if (acceso != null)
            return Resultado<ChatEnvio>.Falla(acceso);

        var consulta = _db.MensajesChat.AsNoTracking().Where(m => m.EnvioId == envioId);
        if (despuesDeId.HasValue)
            consulta = consulta.Where(m => m.Id > despuesDeId.Value);

        // Los más recientes, pero devueltos en orden de conversación (del más viejo al más nuevo).
        var mensajes = await consulta
            .OrderByDescending(m => m.Id)
            .Take(MensajesMaximos)
            .ToListAsync();
        mensajes.Reverse();

        return Resultado<ChatEnvio>.Ok(new ChatEnvio(
            PuedeEscribir(envio!),
            mensajes.Select(m => Vista(m, envio!, usuarioId)).ToList()));
    }

    public async Task<Resultado<MensajeChatVista>> EnviarAsync(int usuarioId, int envioId, string? texto)
    {
        var limpio = texto?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
            return Resultado<MensajeChatVista>.Falla(MensajeVacio);
        if (limpio.Length > LargoMaximo)
            return Resultado<MensajeChatVista>.Falla(MensajeLargo);

        var envio = await _db.Envios.AsNoTracking().FirstOrDefaultAsync(e => e.Id == envioId);
        var acceso = Acceso(envio, usuarioId);
        if (acceso != null)
            return Resultado<MensajeChatVista>.Falla(acceso);
        if (!PuedeEscribir(envio!))
            return Resultado<MensajeChatVista>.Falla(MensajeCerrado);

        var mensaje = new MensajeChat
        {
            EnvioId = envioId,
            AutorId = usuarioId,
            Texto = limpio,
            EnviadoEnUtc = _reloj.AhoraUtc
        };
        _db.MensajesChat.Add(mensaje);
        await _db.SaveChangesAsync();

        return Resultado<MensajeChatVista>.Ok(Vista(mensaje, envio!, usuarioId));
    }

    // Solo el cliente dueño y el repartidor asignado. Antes de que haya repartidor no hay con quién hablar.
    private static string? Acceso(Envio? envio, int usuarioId)
    {
        if (envio == null || (envio.ClienteId != usuarioId && envio.RepartidorId != usuarioId))
            return MensajeNoEsTuEnvio;
        if (envio.RepartidorId == null)
            return MensajeSinRepartidor;
        return null;
    }

    private static bool PuedeEscribir(Envio envio) =>
        envio.Estado == EstadoEnvio.Asignado || envio.Estado == EstadoEnvio.EnRuta;

    private static MensajeChatVista Vista(MensajeChat mensaje, Envio envio, int usuarioId) =>
        new(
            mensaje.Id,
            mensaje.AutorId == usuarioId,
            mensaje.AutorId == envio.ClienteId ? AutorCliente : AutorRepartidor,
            mensaje.Texto,
            mensaje.EnviadoEnUtc);
}
