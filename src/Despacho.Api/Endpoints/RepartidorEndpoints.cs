using Despacho.Api.Contratos;
using Despacho.Api.Seguridad;
using Despacho.Core.Sesiones;
using Despacho.Core.Usuarios;
using Despacho.Negocio.Calificaciones;
using Despacho.Negocio.Direcciones;
using Despacho.Negocio.Envios;
using Despacho.Negocio.Navegacion;

namespace Despacho.Api.Endpoints;

public static class RepartidorEndpoints
{
    public static IEndpointRouteBuilder MapRepartidor(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/repartidor").WithTags("Repartidor");

        grupo.MapGet("/envios-disponibles", async (HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.ListarDisponiblesAsync(usuario.Id);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status403Forbidden);
        }).RequiereRol(Rol.Estandar);

        grupo.MapGet("/mis-entregas", async (HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.ListarMisEntregasAsync(usuario.Id);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status403Forbidden);
        }).RequiereRol(Rol.Estandar);

        grupo.MapGet("/calificaciones", async (HttpContext http, IServicioCalificaciones servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.ResumenDeRepartidorAsync(usuario.Id);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status403Forbidden);
        }).RequiereRol(Rol.Estandar);

        grupo.MapPost("/envios/{id:int}/aceptar", async (int id, HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.AceptarAsync(usuario.Id, id);
            if (resultado.Exito)
                return Results.Ok(new { mensaje = "Envío aceptado." });
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapGet("/envios/{id:int}/ruta", async (int id, HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.VerRutaAsync(usuario.Id, id);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapGet("/envios/{id:int}/direcciones", async (int id, HttpContext http, IServicioDirecciones servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.VerDireccionesAsync(usuario.Id, id);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            if (resultado.Error == GeocodificadorOpenCage.MensajeNoConfigurado || resultado.Error == GeocodificadorOpenCage.MensajeNoDisponible)
                return Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status503ServiceUnavailable);
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapPost("/envios/{id:int}/recoger", async (int id, SolicitudCodigo? solicitud, HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.MarcarRecogidoAsync(usuario.Id, id, solicitud?.Codigo);
            if (resultado.Exito)
                return Results.Ok(new { mensaje = "Paquete recogido. Envío en ruta." });
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapPost("/envios/{id:int}/entregar", async (int id, SolicitudCodigo? solicitud, HttpContext http, IServicioEnvios servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.ConfirmarEntregaAsync(usuario.Id, id, solicitud?.Codigo);
            if (resultado.Exito)
                return Results.Ok(new { mensaje = "Envío entregado." });
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapPost("/envios/{id:int}/ubicacion", async (int id, SolicitudUbicacion? solicitud, HttpContext http, IServicioSeguimiento servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.ActualizarUbicacionAsync(usuario.Id, id, solicitud?.Latitud, solicitud?.Longitud);
            if (resultado.Exito)
                return Results.Ok(new { mensaje = "Ubicación actualizada." });
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar);

        grupo.MapGet("/envios/{id:int}/navegacion", async (int id, double? latitud, double? longitud, HttpContext http, IServicioNavegacion servicio) =>
        {
            var usuario = (UsuarioActual)http.Items[FiltroRol.ClaveUsuario]!;
            var resultado = await servicio.CalcularAsync(usuario.Id, id, latitud, longitud);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            if (resultado.Error == PlanificadorOpenRouteService.MensajeNoConfigurado || resultado.Error == PlanificadorOpenRouteService.MensajeNoDisponible)
                return Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status503ServiceUnavailable);
            return Results.BadRequest(new { error = resultado.Error });
        }).RequiereRol(Rol.Estandar).RequireRateLimiting(LimitesPeticiones.PoliticaApisExternas);

        return app;
    }
}
