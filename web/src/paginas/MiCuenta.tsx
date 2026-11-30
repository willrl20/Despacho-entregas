import { useCallback, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { mensajeDeError } from '../api/cliente'
import { cambiarContrasena } from '../api/contrasenas'
import { cambiarNombre } from '../api/cuentas'
import { cambiarPreferenciaCorreo, verPreferenciaCorreo } from '../api/notificaciones'
import { Boton } from '../componentes/Boton'
import { Campo } from '../componentes/Campo'
import { useContextoInterno } from '../componentes/contextoInterno'
import { Mensaje } from '../componentes/Mensaje'
import { useCarga } from '../componentes/useCarga'
import { useSesion } from '../contexto/useSesion'
import '../estilos/paneles.css'

function PreferenciaCorreo() {
  const cargar = useCallback(() => verPreferenciaCorreo(), [])
  const { datos, error } = useCarga(cargar)
  const [elegido, setElegido] = useState<boolean | null>(null)
  const [guardando, setGuardando] = useState(false)
  const [resultado, setResultado] = useState<{ tipo: 'exito' | 'error'; texto: string } | null>(null)

  const activo = elegido ?? datos

  async function cambiar(nuevo: boolean) {
    setGuardando(true)
    setResultado(null)
    try {
      const guardado = await cambiarPreferenciaCorreo(nuevo)
      setElegido(guardado)
      setResultado({
        tipo: 'exito',
        texto: guardado ? 'Te enviaremos los avisos también por correo.' : 'Ya no te enviaremos avisos por correo.',
      })
    } catch (fallo) {
      setResultado({ tipo: 'error', texto: mensajeDeError(fallo) })
    } finally {
      setGuardando(false)
    }
  }

  return (
    <section className="tarjeta" aria-labelledby="titulo-avisos-correo">
      <h2 id="titulo-avisos-correo">Avisos por correo</h2>
      <p className="tarjeta__apoyo">
        Los avisos siempre aparecen en Notificaciones. El correo de activación y el código para recuperar tu
        contraseña te llegan siempre.
      </p>
      <Mensaje tipo="error" texto={error} />
      {activo !== null && (
        <label className="interruptor">
          <input
            type="checkbox"
            checked={activo}
            disabled={guardando}
            onChange={(evento) => cambiar(evento.target.checked)}
          />
          Recibir los avisos también por correo
        </label>
      )}
      {resultado && <Mensaje tipo={resultado.tipo} texto={resultado.texto} />}
    </section>
  )
}

function TuNombre({ actual }: { actual: string | null }) {
  const { actualizarNombre } = useSesion()
  const [nombre, setNombre] = useState(actual ?? '')
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [exito, setExito] = useState<string | null>(null)

  async function guardar(evento: FormEvent) {
    evento.preventDefault()
    setError(null)
    setExito(null)
    setGuardando(true)
    try {
      const respuesta = await cambiarNombre(nombre.trim())
      setNombre(respuesta.nombre)
      actualizarNombre(respuesta.nombre)
      setExito(respuesta.mensaje)
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <section className="tarjeta" aria-labelledby="titulo-tu-nombre">
      <h2 id="titulo-tu-nombre">Tu nombre</h2>
      {actual === null && (
        <p className="tarjeta__apoyo">
          Tu cuenta todavía no tiene nombre. Si haces entregas, es lo que verán tus clientes.
        </p>
      )}
      <form className="formulario" onSubmit={guardar} noValidate>
        <Campo
          etiqueta="Nombre y apellido"
          autoComplete="name"
          maxLength={60}
          value={nombre}
          onChange={(e) => setNombre(e.target.value)}
          required
        />
        <Mensaje tipo="error" texto={error} />
        <Mensaje tipo="exito" texto={exito} />
        <Boton type="submit" cargando={guardando} disabled={nombre.trim() === (actual ?? '')}>
          Guardar nombre
        </Boton>
      </form>
    </section>
  )
}

function CambiarContrasena() {
  const [actual, setActual] = useState('')
  const [nueva, setNueva] = useState('')
  const [repetida, setRepetida] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [exito, setExito] = useState<string | null>(null)

  async function enviar(evento: FormEvent) {
    evento.preventDefault()
    setError(null)
    setExito(null)
    if (nueva !== repetida) {
      setError('La contraseña nueva y su repetición no coinciden.')
      return
    }
    setEnviando(true)
    try {
      const respuesta = await cambiarContrasena(actual, nueva)
      setExito(respuesta.mensaje)
      setActual('')
      setNueva('')
      setRepetida('')
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <section className="tarjeta" aria-labelledby="titulo-cambiar-contrasena">
      <h2 id="titulo-cambiar-contrasena">Cambiar contraseña</h2>
      <form className="formulario" onSubmit={enviar} noValidate>
        <Campo
          etiqueta="Contraseña actual"
          type="password"
          autoComplete="current-password"
          value={actual}
          onChange={(e) => setActual(e.target.value)}
          required
        />
        <Campo
          etiqueta="Contraseña nueva"
          type="password"
          autoComplete="new-password"
          ayuda="Mínimo 8 caracteres, con letras y números."
          value={nueva}
          onChange={(e) => setNueva(e.target.value)}
          required
        />
        <Campo
          etiqueta="Repite la contraseña nueva"
          type="password"
          autoComplete="new-password"
          value={repetida}
          onChange={(e) => setRepetida(e.target.value)}
          required
        />
        <Mensaje tipo="error" texto={error} />
        <Mensaje tipo="exito" texto={exito} />
        <Boton type="submit" variante="principal" cargando={enviando}>
          Cambiar contraseña
        </Boton>
      </form>
    </section>
  )
}

export function MiCuenta() {
  const { usuario } = useSesion()
  const { puedeRepartir, cargandoPermisos } = useContextoInterno()

  if (!usuario) return null

  return (
    <>
      <h1>Mi cuenta</h1>

      <section className="tarjeta" aria-labelledby="titulo-datos-cuenta">
        <h2 id="titulo-datos-cuenta">Tus datos</h2>
        <dl className="datos-cortos">
          <dt>Nombre</dt>
          <dd>{usuario.nombre ?? 'Sin nombre'}</dd>
          <dt>Correo</dt>
          <dd>{usuario.correo}</dd>
          <dt>Tipo de cuenta</dt>
          <dd>{usuario.rol === 'Administrador' ? 'Administrador' : 'Estándar'}</dd>
          <dt>Repartidor</dt>
          <dd>{cargandoPermisos ? '...' : puedeRepartir ? 'Sí, puedes aceptar envíos' : 'No'}</dd>
        </dl>
        {!cargandoPermisos && !puedeRepartir && (
          <Link className="boton boton--secundario" to="/ser-repartidor">
            Quiero ser repartidor
          </Link>
        )}
      </section>

      <TuNombre actual={usuario.nombre} />
      <PreferenciaCorreo />
      <CambiarContrasena />
    </>
  )
}
