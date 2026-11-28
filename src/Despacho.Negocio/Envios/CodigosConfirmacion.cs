using System.Security.Cryptography;
using System.Text;

namespace Despacho.Negocio.Envios;

public static class CodigosConfirmacion
{
    public const int Digitos = 4;
    public const int IntentosMaximos = 5;

    public static string Generar()
    {
        var tope = (int)Math.Pow(10, Digitos);
        return RandomNumberGenerator.GetInt32(tope).ToString().PadLeft(Digitos, '0');
    }

    public static (string Recogida, string Entrega) GenerarPar()
    {
        var recogida = Generar();
        var entrega = Generar();
        while (entrega == recogida)
            entrega = Generar();

        return (recogida, entrega);
    }

    public static bool Coincide(string? esperado, string? recibido)
    {
        if (esperado == null || recibido == null)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(esperado),
            Encoding.UTF8.GetBytes(recibido.Trim()));
    }
}
