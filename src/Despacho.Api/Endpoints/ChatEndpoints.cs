using Despacho.Api.Contratos;
using Despacho.Api.Seguridad;
using Despacho.Core.Sesiones;
using Despacho.Negocio.Chat;

namespace Despacho.Api.Endpoints;

// Chat de un envío entre el cliente y el repartidor asignado. El servicio comprueba quién participa.
public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChat(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/envios/{id:int}/chat").WithTags("Chat");

        grupo.MapGet("/", async (int id, int? despuesDe, HttpContext http, IServicioChat servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.VerAsync(usuario.Id, id, despuesDe);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereSesion();

        grupo.MapPost("/", async (int id, SolicitudMensajeChat? solicitud, HttpContext http, IServicioChat servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.EnviarAsync(usuario.Id, id, solicitud?.Texto);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereSesion();

        return app;
    }
}
