using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Despacho.Core.Correos;

namespace Despacho.EnviadorCorreos;

public sealed class RemitenteSmtp : IRemitenteCorreo
{
    private const string NombreRemitente = "DashGo";
    private static readonly string RutaLogo = Path.Combine(AppContext.BaseDirectory, "Recursos", "dashgo-logo.png");

    private readonly OpcionesSmtp _opciones;

    public RemitenteSmtp(OpcionesSmtp opciones)
    {
        _opciones = opciones;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpo)
    {
        using var cliente = new SmtpClient(_opciones.Host, _opciones.Puerto)
        {
            EnableSsl = true,
            Credentials = new System.Net.NetworkCredential(_opciones.Usuario, _opciones.Contrasena)
        };

        using var mensaje = new MailMessage
        {
            From = new MailAddress(_opciones.Remitente, NombreRemitente),
            Subject = asunto,
            SubjectEncoding = Encoding.UTF8
        };
        mensaje.To.Add(destinatario);

        // Dos versiones: texto plano para los programas que no muestran HTML, y HTML con el logo.
        mensaje.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(cuerpo, Encoding.UTF8, MediaTypeNames.Text.Plain));

        var html = AlternateView.CreateAlternateViewFromString(PlantillaCorreo.Html(asunto, cuerpo), Encoding.UTF8, MediaTypeNames.Text.Html);
        if (File.Exists(RutaLogo))
        {
            html.LinkedResources.Add(new LinkedResource(RutaLogo, "image/png")
            {
                ContentId = PlantillaCorreo.IdLogo,
                TransferEncoding = TransferEncoding.Base64
            });
        }
        mensaje.AlternateViews.Add(html);

        await cliente.SendMailAsync(mensaje);
    }
}
