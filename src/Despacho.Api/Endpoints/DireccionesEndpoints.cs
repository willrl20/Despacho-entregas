using Despacho.Api.Seguridad;
using Despacho.Negocio.Direcciones;

namespace Despacho.Api.Endpoints;

public static class DireccionesEndpoints
{
    public static IEndpointRouteBuilder MapDirecciones(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/direcciones").WithTags("Direcciones");

        grupo.MapGet("/buscar", async (string? texto, IServicioDirecciones servicio) =>
        {
            var resultado = await servicio.BuscarAsync(texto);
            if (resultado.Exito)
                return Results.Ok(resultado.Valor);
            return TraducirError(resultado.Error!);
        }).RequiereSesion().RequireRateLimiting(LimitesPeticiones.PoliticaApisExternas);

        grupo.MapGet("/punto", async (string? latitud, string? longitud, IServicioDirecciones servicio) =>
        {
            var resultado = await servicio.ObtenerDireccionDePuntoAsync(latitud, longitud);
            if (resultado.Exito)
                return Results.Ok(new { direccion = resultado.Valor });
            return TraducirError(resultado.Error!);
        }).RequiereSesion().RequireRateLimiting(LimitesPeticiones.PoliticaApisExternas);

        return app;
    }

    private static IResult TraducirError(string error)
    {
        if (error == GeocodificadorOpenCage.MensajeNoConfigurado || error == GeocodificadorOpenCage.MensajeNoDisponible)
            return Results.Json(new { error }, statusCode: StatusCodes.Status503ServiceUnavailable);
        return Results.BadRequest(new { error });
    }
}
