using Despacho.Core.Comun;
using Despacho.Core.Datos;

namespace Despacho.Core.Usuarios;

public sealed class ServicioPerfil : IServicioPerfil
{
    public const string MensajeCuentaNoEncontrada = "No encontramos tu cuenta.";

    private readonly CoreDbContext _db;

    public ServicioPerfil(CoreDbContext db)
    {
        _db = db;
    }

    public async Task<Resultado<string>> CambiarNombreAsync(int usuarioId, string? nombre)
    {
        var limpio = NombreUsuario.Normalizar(nombre);
        if (limpio is null)
            return Resultado<string>.Falla(NombreUsuario.MensajeInvalido);

        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario is null)
            return Resultado<string>.Falla(MensajeCuentaNoEncontrada);

        usuario.Nombre = limpio;
        await _db.SaveChangesAsync();
        return Resultado<string>.Ok(limpio);
    }
}
