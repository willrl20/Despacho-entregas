using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Despacho.Core.Correos;

// Arma la versión HTML de un correo a partir del texto que guarda la cola.
// El texto sigue siendo la fuente: se envía también como versión de texto plano.
public static class PlantillaCorreo
{
    public const string IdLogo = "logo-dashgo";

    private const string Fondo = "#0d3b40";
    private const string Principal = "#ff9f1c";
    private const string Texto = "#16302f";
    private const string TextoSuave = "#5b7372";

    private static readonly Regex Enlace = new(@"https?://[^\s<>""]+", RegexOptions.Compiled);
    private static readonly Regex Codigo = new(@"\b\d{6}\b", RegexOptions.Compiled);

    public static string Html(string asunto, string cuerpo)
    {
        var contenido = new StringBuilder();
        foreach (var parrafo in Parrafos(cuerpo))
            AgregarParrafo(contenido, parrafo);

        return $"""
            <!DOCTYPE html>
            <html lang="es">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{Codificar(asunto)}</title>
            </head>
            <body style="margin:0;padding:0;background:#eef4f4;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#eef4f4;">
            <tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;background:#ffffff;border-radius:16px;overflow:hidden;font-family:Arial,Helvetica,sans-serif;">
            <tr><td style="background:{Fondo};padding:20px 28px;">
            <img src="cid:{IdLogo}" width="40" height="40" alt="" style="vertical-align:middle;border:0;border-radius:10px;">
            <span style="vertical-align:middle;margin-left:10px;font-size:24px;font-weight:bold;font-style:italic;color:#ffffff;">Dash<span style="color:{Principal};">Go</span></span>
            </td></tr>
            <tr><td style="padding:28px 28px 8px;">
            <h1 style="margin:0 0 16px;font-size:22px;line-height:1.3;color:{Texto};">{Codificar(asunto)}</h1>
            {contenido}
            </td></tr>
            <tr><td style="padding:16px 28px 28px;font-size:13px;line-height:1.5;color:{TextoSuave};">
            Si no esperabas este correo, puedes ignorarlo.
            </td></tr>
            </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }

    public static string TextoBoton(string url) =>
        url.Contains("/activar", StringComparison.OrdinalIgnoreCase) ? "Activar mi cuenta" : "Abrir DashGo";

    private static IEnumerable<string> Parrafos(string cuerpo) =>
        cuerpo.Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void AgregarParrafo(StringBuilder salida, string parrafo)
    {
        var enlace = Enlace.Match(parrafo);
        if (!enlace.Success)
        {
            salida.Append(Parrafo(parrafo));
            return;
        }

        var texto = Enlace.Replace(parrafo, string.Empty).Trim().TrimEnd(':').Trim();
        if (texto.Length > 0)
            salida.Append(Parrafo(texto + "."));

        var url = enlace.Value;
        salida.Append($"""
            <p style="margin:8px 0 24px;"><a href="{Codificar(url)}" style="display:inline-block;background:{Principal};color:{Fondo};font-size:16px;font-weight:bold;text-decoration:none;padding:14px 28px;border-radius:10px;">{TextoBoton(url)}</a></p>
            <p style="margin:0 0 16px;font-size:13px;line-height:1.5;color:{TextoSuave};">Si el botón no funciona, copia esta dirección en el navegador:<br><span style="word-break:break-all;">{Codificar(url)}</span></p>
            """);
    }

    private static string Parrafo(string texto)
    {
        // Codifica todo el texto y después resalta los códigos de 6 números (ya codificados, son solo dígitos).
        var html = Codigo.Replace(Codificar(texto), codigo =>
            $"<strong style=\"display:inline-block;font-size:26px;letter-spacing:6px;color:{Fondo};background:#fff3e0;padding:6px 12px;border-radius:8px;\">{codigo.Value}</strong>");
        return $"<p style=\"margin:0 0 16px;font-size:16px;line-height:1.6;color:{Texto};\">{html}</p>\n";
    }

    private static string Codificar(string texto) => WebUtility.HtmlEncode(texto);
}
