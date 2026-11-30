using System.Security.Cryptography;
using System.Text;

namespace Despacho.Core.Seguridad;

// La base guarda solo la huella SHA-256 del token, nunca el token. Si alguien obtiene una copia
// de la base, no puede usar esas huellas para entrar: el servidor siempre espera el token original.
// Los tokens son 32 bytes aleatorios, así que no hace falta un hash lento como el de las contraseñas.
public static class HuellaToken
{
    public static string Calcular(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
