using System.Text.RegularExpressions;

namespace Despacho.Core.Usuarios;

// Nombre con el que la persona aparece ante otros usuarios (por ejemplo, el cliente ve el de su repartidor).
public static class NombreUsuario
{
    public const int LargoMinimo = 2;
    public const int LargoMaximo = 60;
    public const string MensajeInvalido = "Escribe tu nombre, de 2 a 60 letras.";

    private static readonly Regex Espacios = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex Permitidos = new(@"^[\p{L}][\p{L}\p{M} .'\-]*$", RegexOptions.Compiled);

    // Devuelve el nombre limpio (sin espacios de más) o null si no es válido.
    public static string? Normalizar(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return null;

        var limpio = Espacios.Replace(nombre.Trim(), " ");
        if (limpio.Length < LargoMinimo || limpio.Length > LargoMaximo)
            return null;

        return Permitidos.IsMatch(limpio) ? limpio : null;
    }
}
