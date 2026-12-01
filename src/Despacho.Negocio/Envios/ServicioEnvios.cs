using Despacho.Core.Comun;
using Despacho.Core.Notificaciones;
using Despacho.Core.Permisos;
using Despacho.Negocio.Datos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Despacho.Negocio.Envios;

public sealed class ServicioEnvios : IServicioEnvios
{
    private readonly NegocioDbContext _db;
    private readonly IServicioPermisos _permisos;
    private readonly IReloj _reloj;

    public const string MensajeDatosInvalidos = "Los datos del envío no son válidos.";
    public const string MensajeMuyLejos = "La distancia no puede pasar de 30 km.";
    public const string MensajeSinPermiso = "Necesitas el permiso Repartidor aprobado.";
    public const string MensajeNoExiste = "El envío no existe.";
    public const string MensajePropio = "No puedes aceptar tu propio envío.";
    public const string MensajeNoDisponible = "El envío ya no está disponible.";
    public const string MensajeNoEsTuEnvio = "No eres el repartidor de este envío.";
    public const string MensajeTransicionInvalida = "El envío no puede cambiar a ese estado.";
    public const string MensajeNoPuedeCancelar = "Solo el cliente del envío o un Administrador pueden cancelarlo.";
    public const string MensajeSinRuta = "No puedes ver la ruta de este envío.";
    public const string MensajeMetodoPagoInvalido = "Elige cómo vas a pagar: Efectivo o Tarjeta.";
    public const string MensajeTipoLugarInvalido = "El tipo de lugar no es válido. Elige Casa, Edificio, Negocio u Otro.";
    public const string MensajeEdificioSinNombre = "Si el lugar es un edificio, escribe el nombre de la torre o edificio.";
    public const string MensajeDetallesDireccionMuyLargos = "Los detalles de la dirección son demasiado largos.";

    public const string MensajeCodigoRecogidaIncorrecto = "El código no es correcto. Pídeselo a la persona que te entrega el paquete.";
    public const string MensajeCodigoEntregaIncorrecto = "El código no es correcto. Pídeselo a la persona que lo recibe.";
    public const string MensajeDemasiadosIntentos = "Demasiados intentos. Comunícate con el cliente.";
    public const string MensajeIntenteDeNuevo = "No pudimos procesar la solicitud. Inténtalo de nuevo.";

    private const int IntentosPorConflicto = 5;

    private sealed record Validado(
        ModalidadEnvio Modalidad,
        TamanoPaquete Tamano,
        double DistanciaKm,
        decimal Costo,
        TipoLugar OrigenTipoLugar,
        TipoLugar DestinoTipoLugar,
        MetodoPago MetodoPago);

    public const string TituloEnvioAceptado = "Tu envío fue aceptado";
    public const string TituloEnvioEntregado = "Tu envío fue entregado";

    private readonly IServicioNotificaciones _notificaciones;
    private readonly ILogger _logger;

    public ServicioEnvios(NegocioDbContext db, IServicioPermisos permisos, IReloj reloj, IServicioNotificaciones notificaciones, ILogger<ServicioEnvios>? logger = null)
    {
        _db = db;
        _permisos = permisos;
        _reloj = reloj;
        _notificaciones = notificaciones;
        _logger = logger ?? NullLogger<ServicioEnvios>.Instance;
    }

    private static Resultado<Validado> Validar(DatosEnvio? datos)
    {
        if (datos == null)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (!Enum.TryParse<ModalidadEnvio>(datos.Modalidad, true, out var modalidad) || !Enum.IsDefined(modalidad))
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (!Enum.TryParse<TamanoPaquete>(datos.Tamano, true, out var tamano) || !Enum.IsDefined(tamano))
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (!LatitudValida(datos.OrigenLatitud) || !LatitudValida(datos.DestinoLatitud)
            || !LongitudValida(datos.OrigenLongitud) || !LongitudValida(datos.DestinoLongitud))
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (string.IsNullOrWhiteSpace(datos.ContactoNombre) || datos.ContactoNombre.Length > 100)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (string.IsNullOrWhiteSpace(datos.ContactoTelefono) || datos.ContactoTelefono.Length > 20)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (string.IsNullOrWhiteSpace(datos.DescripcionPaquete) || datos.DescripcionPaquete.Length > 200)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (datos.OrigenReferencia != null && datos.OrigenReferencia.Trim().Length > 200)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (datos.DestinoReferencia != null && datos.DestinoReferencia.Trim().Length > 200)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (!TryParseTipoLugar(datos.OrigenTipoLugar, out var origenTipo)
            || !TryParseTipoLugar(datos.DestinoTipoLugar, out var destinoTipo))
            return Resultado<Validado>.Falla(MensajeTipoLugarInvalido);

        var errorOrigen = ValidarDetalleDireccion(
            origenTipo,
            datos.OrigenEdificio,
            datos.OrigenPiso,
            datos.OrigenApartamento,
            datos.OrigenIndicaciones);

        if (errorOrigen != null)
            return Resultado<Validado>.Falla(errorOrigen);

        var errorDestino = ValidarDetalleDireccion(
            destinoTipo,
            datos.DestinoEdificio,
            datos.DestinoPiso,
            datos.DestinoApartamento,
            datos.DestinoIndicaciones);

        if (errorDestino != null)
            return Resultado<Validado>.Falla(errorDestino);

        // Si no llega (versiones anteriores de la página), se toma efectivo.
        var metodoPago = MetodoPago.Efectivo;
        if (!string.IsNullOrWhiteSpace(datos.MetodoPago)
            && (!Enum.TryParse(datos.MetodoPago.Trim(), true, out metodoPago) || !Enum.IsDefined(metodoPago) || datos.MetodoPago.Trim().All(char.IsDigit)))
            return Resultado<Validado>.Falla(MensajeMetodoPagoInvalido);

        var distancia = TarifaEnvio.CalcularDistanciaKm(datos.OrigenLatitud, datos.OrigenLongitud, datos.DestinoLatitud, datos.DestinoLongitud);
        if (distancia < 0.05)
            return Resultado<Validado>.Falla(MensajeDatosInvalidos);

        if (distancia > TarifaEnvio.DistanciaMaximaKm)
            return Resultado<Validado>.Falla(MensajeMuyLejos);

        return Resultado<Validado>.Ok(new Validado(
            modalidad,
            tamano,
            distancia,
            TarifaEnvio.CalcularCosto(distancia, tamano),
            origenTipo,
            destinoTipo,
            metodoPago));
    }

    private static bool TryParseTipoLugar(string? valor, out TipoLugar tipo)
    {
        tipo = TipoLugar.Otro;

        if (string.IsNullOrWhiteSpace(valor))
            return true;

        var texto = valor.Trim();
        foreach (var opcion in Enum.GetValues<TipoLugar>())
        {
            if (string.Equals(opcion.ToString(), texto, StringComparison.OrdinalIgnoreCase))
            {
                tipo = opcion;
                return true;
            }
        }

        return false;
    }

    private static string? ValidarDetalleDireccion(
        TipoLugar tipo,
        string? edificio,
        string? piso,
        string? apartamento,
        string? indicaciones)
    {
        if (tipo == TipoLugar.Edificio && string.IsNullOrWhiteSpace(edificio))
            return MensajeEdificioSinNombre;

        if (ExcedeLongitud(edificio, 100)
            || ExcedeLongitud(piso, 20)
            || ExcedeLongitud(apartamento, 20)
            || ExcedeLongitud(indicaciones, 150))
            return MensajeDetallesDireccionMuyLargos;

        return null;
    }

    private static bool ExcedeLongitud(string? valor, int maximo) => valor != null && valor.Trim().Length > maximo;

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static bool LatitudValida(double valor) => valor >= -90 && valor <= 90;

    private static bool LongitudValida(double valor) => valor >= -180 && valor <= 180;

    public Resultado<Cotizacion> Cotizar(DatosEnvio? datos)
    {
        var validado = Validar(datos);
        if (!validado.Exito)
            return Resultado<Cotizacion>.Falla(validado.Error!);

        return Resultado<Cotizacion>.Ok(new Cotizacion(validado.Valor!.DistanciaKm, validado.Valor.Costo, EstimadorViaje.Minutos(validado.Valor.DistanciaKm)));
    }

    public async Task<Resultado<int>> CrearAsync(int clienteId, DatosEnvio? datos)
    {
        var validado = Validar(datos);
        if (!validado.Exito)
            return Resultado<int>.Falla(validado.Error!);

        var v = validado.Valor!;
        var d = datos!;

        var envio = new Envio
        {
            ClienteId = clienteId,
            Modalidad = v.Modalidad,
            OrigenLatitud = d.OrigenLatitud,
            OrigenLongitud = d.OrigenLongitud,
            OrigenReferencia = Limpiar(d.OrigenReferencia),
            OrigenTipoLugar = v.OrigenTipoLugar,
            OrigenEdificio = v.OrigenTipoLugar == TipoLugar.Edificio ? Limpiar(d.OrigenEdificio) : null,
            OrigenPiso = v.OrigenTipoLugar == TipoLugar.Edificio ? Limpiar(d.OrigenPiso) : null,
            OrigenApartamento = v.OrigenTipoLugar == TipoLugar.Edificio ? Limpiar(d.OrigenApartamento) : null,
            OrigenIndicaciones = Limpiar(d.OrigenIndicaciones),
            DestinoLatitud = d.DestinoLatitud,
            DestinoLongitud = d.DestinoLongitud,
            DestinoReferencia = Limpiar(d.DestinoReferencia),
            DestinoTipoLugar = v.DestinoTipoLugar,
            DestinoEdificio = v.DestinoTipoLugar == TipoLugar.Edificio ? Limpiar(d.DestinoEdificio) : null,
            DestinoPiso = v.DestinoTipoLugar == TipoLugar.Edificio ? Limpiar(d.DestinoPiso) : null,
            DestinoApartamento = v.DestinoTipoLugar == TipoLugar.Edificio ? Limpiar(d.DestinoApartamento) : null,
            DestinoIndicaciones = Limpiar(d.DestinoIndicaciones),
            ContactoNombre = d.ContactoNombre!.Trim(),
            ContactoTelefono = d.ContactoTelefono!.Trim(),
            DescripcionPaquete = d.DescripcionPaquete!.Trim(),
            Tamano = v.Tamano,
            DistanciaKm = v.DistanciaKm,
            Costo = v.Costo,
            MetodoPago = v.MetodoPago,
            CreadoEnUtc = _reloj.AhoraUtc
        };

        envio.RegistrarCreacion(clienteId, _reloj.AhoraUtc);

        var codigos = CodigosConfirmacion.GenerarPar();
        envio.CodigoRecogida = codigos.Recogida;
        envio.CodigoEntrega = codigos.Entrega;

        _db.Envios.Add(envio);
        await _db.SaveChangesAsync();

        return Resultado<int>.Ok(envio.Id);
    }

    public async Task<IReadOnlyList<EnvioCliente>> ListarDeClienteAsync(int clienteId)
    {
        return await _db.Envios
            .Where(e => e.ClienteId == clienteId)
            .OrderByDescending(e => e.CreadoEnUtc)
            .Select(e => new EnvioCliente(
                e.Id,
                e.Modalidad.ToString(),
                e.Estado.ToString(),
                e.DescripcionPaquete,
                e.Tamano.ToString(),
                e.DistanciaKm,
                e.Costo,
                e.RepartidorId,
                e.CreadoEnUtc,
                EstimadorViaje.Minutos(e.DistanciaKm),
                e.CodigoRecogida,
                e.CodigoEntrega,
                e.OrigenTipoLugar.ToString(),
                e.OrigenEdificio,
                e.OrigenPiso,
                e.OrigenApartamento,
                e.OrigenIndicaciones,
                e.DestinoTipoLugar.ToString(),
                e.DestinoEdificio,
                e.DestinoPiso,
                e.DestinoApartamento,
                e.DestinoIndicaciones,
                e.MetodoPago.ToString(),
                e.Calificacion))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<EnvioResumen>> ListarTodosAsync()
    {
        return await _db.Envios
            .OrderByDescending(e => e.CreadoEnUtc)
            .Select(e => new EnvioResumen(
                e.Id,
                e.Modalidad.ToString(),
                e.Estado.ToString(),
                e.DescripcionPaquete,
                e.Tamano.ToString(),
                e.DistanciaKm,
                e.Costo,
                e.RepartidorId,
                e.CreadoEnUtc,
                EstimadorViaje.Minutos(e.DistanciaKm),
                e.MetodoPago.ToString()))
            .ToListAsync();
    }

    public async Task<Resultado> CancelarAsync(int usuarioId, bool esAdministrador, int envioId)
    {
        var envio = await _db.Envios.FindAsync(envioId);
        if (envio == null)
            return Resultado.Falla(MensajeNoExiste);

        if (!esAdministrador && envio.ClienteId != usuarioId)
            return Resultado.Falla(MensajeNoPuedeCancelar);

        // El estado es token de concurrencia: si un repartidor lo aceptó o lo recogió mientras tanto,
        // el guardado choca. Se vuelve a leer el envío y se decide con su estado real.
        for (var intento = 0; intento < IntentosPorConflicto; intento++)
        {
            if (!envio.CambiarEstado(EstadoEnvio.Cancelado, _reloj.AhoraUtc, usuarioId))
                return Resultado.Falla(MensajeTransicionInvalida);

            try
            {
                await _db.SaveChangesAsync();
                return Resultado.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.ChangeTracker.Clear();
                envio = await _db.Envios.FindAsync(envioId);
                if (envio == null)
                    return Resultado.Falla(MensajeNoExiste);
            }
        }

        return Resultado.Falla(MensajeIntenteDeNuevo);
    }

    public async Task<Resultado<IReadOnlyList<EnvioDisponible>>> ListarDisponiblesAsync(int repartidorId)
    {
        if (!await _permisos.TienePermisoAsync(repartidorId, Permiso.Repartidor))
            return Resultado<IReadOnlyList<EnvioDisponible>>.Falla(MensajeSinPermiso);

        var envios = await _db.Envios
            .Where(e => e.Estado == EstadoEnvio.Pendiente)
            .OrderBy(e => e.CreadoEnUtc)
            .Select(e => new EnvioDisponible(
                e.Id,
                e.Tamano.ToString(),
                e.DistanciaKm,
                e.Costo,
                e.CreadoEnUtc,
                EstimadorViaje.Minutos(e.DistanciaKm),
                e.MetodoPago.ToString()))
            .ToListAsync();

        return Resultado<IReadOnlyList<EnvioDisponible>>.Ok(envios);
    }

    public async Task<Resultado<IReadOnlyList<EnvioResumen>>> ListarMisEntregasAsync(int repartidorId)
    {
        if (!await _permisos.TienePermisoAsync(repartidorId, Permiso.Repartidor))
            return Resultado<IReadOnlyList<EnvioResumen>>.Falla(MensajeSinPermiso);

        var entregas = await _db.Envios
            .Where(e => e.RepartidorId == repartidorId)
            .OrderBy(e => e.Estado == EstadoEnvio.Asignado || e.Estado == EstadoEnvio.EnRuta ? 0 : 1)
            .ThenByDescending(e => e.CreadoEnUtc)
            .ThenByDescending(e => e.Id)
            .Select(e => new EnvioResumen(
                e.Id,
                e.Modalidad.ToString(),
                e.Estado.ToString(),
                e.DescripcionPaquete,
                e.Tamano.ToString(),
                e.DistanciaKm,
                e.Costo,
                e.RepartidorId,
                e.CreadoEnUtc,
                EstimadorViaje.Minutos(e.DistanciaKm),
                e.MetodoPago.ToString()))
            .ToListAsync();

        return Resultado<IReadOnlyList<EnvioResumen>>.Ok(entregas);
    }

    public async Task<Resultado> AceptarAsync(int repartidorId, int envioId)
    {
        if (!await _permisos.TienePermisoAsync(repartidorId, Permiso.Repartidor))
            return Resultado.Falla(MensajeSinPermiso);

        var envio = await _db.Envios.FindAsync(envioId);
        if (envio == null)
            return Resultado.Falla(MensajeNoExiste);

        if (envio.ClienteId == repartidorId)
            return Resultado.Falla(MensajePropio);

        if (!envio.CambiarEstado(EstadoEnvio.Asignado, _reloj.AhoraUtc, repartidorId))
            return Resultado.Falla(MensajeNoDisponible);

        envio.RepartidorId = repartidorId;

        // Dos repartidores pueden tocar "Aceptar" a la vez. El estado es token de concurrencia: SQL Server solo
        // guarda si el envío sigue Pendiente, así que el segundo choca y recibe "ya no está disponible".
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return Resultado.Falla(MensajeNoDisponible);
        }

        await AvisoSeguro.EjecutarAsync(_logger, "EnvioAceptado", envio.ClienteId, () =>
            _notificaciones.NotificarAsync(
                envio.ClienteId,
                TituloEnvioAceptado,
                $"Tu envío #{envio.Id} fue aceptado por un repartidor.",
                TiposNotificacionEnvio.EnvioAceptado));

        return Resultado.Ok();
    }

    public async Task<Resultado<RutaEnvio>> VerRutaAsync(int repartidorId, int envioId)
    {
        var envio = await _db.Envios.FindAsync(envioId);
        if (envio == null)
            return Resultado<RutaEnvio>.Falla(MensajeNoExiste);

        if (envio.RepartidorId != repartidorId || (envio.Estado != EstadoEnvio.Asignado && envio.Estado != EstadoEnvio.EnRuta))
            return Resultado<RutaEnvio>.Falla(MensajeSinRuta);

        return Resultado<RutaEnvio>.Ok(new RutaEnvio(
            envio.Id,
            envio.Modalidad.ToString(),
            envio.Estado.ToString(),
            envio.OrigenLatitud,
            envio.OrigenLongitud,
            envio.OrigenReferencia,
            envio.DestinoLatitud,
            envio.DestinoLongitud,
            envio.DestinoReferencia,
            envio.ContactoNombre,
            envio.ContactoTelefono,
            envio.DescripcionPaquete,
            envio.Tamano.ToString(),
            envio.OrigenTipoLugar.ToString(),
            envio.OrigenEdificio,
            envio.OrigenPiso,
            envio.OrigenApartamento,
            envio.OrigenIndicaciones,
            envio.DestinoTipoLugar.ToString(),
            envio.DestinoEdificio,
            envio.DestinoPiso,
            envio.DestinoApartamento,
            envio.DestinoIndicaciones,
            envio.MetodoPago.ToString()));
    }

    public Task<Resultado> MarcarRecogidoAsync(int repartidorId, int envioId, string? codigo) =>
        CambiarComoRepartidorAsync(repartidorId, envioId, EstadoEnvio.EnRuta, codigo);

    public Task<Resultado> ConfirmarEntregaAsync(int repartidorId, int envioId, string? codigo) =>
        CambiarComoRepartidorAsync(repartidorId, envioId, EstadoEnvio.Entregado, codigo);

    private async Task<Resultado> CambiarComoRepartidorAsync(int repartidorId, int envioId, EstadoEnvio nuevo, string? codigo)
    {
        Envio? envio = null;
        Resultado? resultado = null;

        for (var intento = 0; intento < IntentosPorConflicto && resultado == null; intento++)
        {
            if (intento > 0)
                _db.ChangeTracker.Clear();

            envio = await _db.Envios.FindAsync(envioId);

            try
            {
                resultado = await ProcesarCambioAsync(envio, repartidorId, nuevo, codigo);
            }
            catch (DbUpdateConcurrencyException)
            {
                resultado = null;
            }
        }

        if (resultado == null)
            return Resultado.Falla(MensajeIntenteDeNuevo);

        if (!resultado.Exito || envio == null)
            return resultado;

        if (nuevo == EstadoEnvio.Entregado)
        {
            await AvisoSeguro.EjecutarAsync(_logger, "EnvioEntregado", envio.ClienteId, () =>
                _notificaciones.NotificarAsync(
                    envio.ClienteId,
                    TituloEnvioEntregado,
                    $"Tu envío #{envio.Id} fue entregado.",
                    TiposNotificacionEnvio.EnvioEntregado));
        }

        return Resultado.Ok();
    }

    private async Task<Resultado> ProcesarCambioAsync(Envio? envio, int repartidorId, EstadoEnvio nuevo, string? codigo)
    {
        if (envio == null)
            return Resultado.Falla(MensajeNoExiste);

        if (envio.RepartidorId != repartidorId)
            return Resultado.Falla(MensajeNoEsTuEnvio);

        if (!MaquinaEstadosEnvio.PuedeCambiar(envio.Estado, nuevo))
            return Resultado.Falla(MensajeTransicionInvalida);

        var recogiendo = nuevo == EstadoEnvio.EnRuta;
        var intentos = recogiendo ? envio.IntentosRecogida : envio.IntentosEntrega;
        if (intentos >= CodigosConfirmacion.IntentosMaximos)
            return Resultado.Falla(MensajeDemasiadosIntentos);

        var esperado = recogiendo ? envio.CodigoRecogida : envio.CodigoEntrega;
        if (!CodigosConfirmacion.Coincide(esperado, codigo))
        {
            if (recogiendo)
                envio.IntentosRecogida++;
            else
                envio.IntentosEntrega++;

            await _db.SaveChangesAsync();

            return Resultado.Falla(recogiendo ? MensajeCodigoRecogidaIncorrecto : MensajeCodigoEntregaIncorrecto);
        }

        envio.CambiarEstado(nuevo, _reloj.AhoraUtc, repartidorId);

        if (nuevo == EstadoEnvio.Entregado)
        {
            envio.EntregadoEnUtc = _reloj.AhoraUtc;
            // El pago se cobra al entregar, con el método que eligió el cliente.
            envio.Pago = new PagoEnvio
            {
                Metodo = envio.MetodoPago,
                Monto = envio.Costo,
                RepartidorId = repartidorId,
                CobradoEnUtc = _reloj.AhoraUtc
            };
        }

        await _db.SaveChangesAsync();

        return Resultado.Ok();
    }
}
