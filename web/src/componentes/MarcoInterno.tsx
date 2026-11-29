import { useState } from 'react'
import { Link, Outlet, useLocation } from 'react-router-dom'
import '../estilos/interno.css'
import { useSesion } from '../contexto/useSesion'
import { usePermisoRepartidor } from '../contexto/usePermisoRepartidor'
import { Boton } from './Boton'
import type { ContextoInterno } from './contextoInterno'
import { Logo } from './Logo'
import { useAvisosSinLeer } from './useAvisosSinLeer'

interface OpcionMenu {
  ruta: string
  texto: string
  corto: string
  activa: boolean
  contador?: number
}

export function MarcoInterno() {
  const { usuario, cerrarSesion } = useSesion()
  const { pathname } = useLocation()
  const permisos = usePermisoRepartidor(usuario?.id ?? null)
  const [cerrando, setCerrando] = useState(false)
  const sinLeer = useAvisosSinLeer(usuario !== null)

  if (!usuario) return null

  async function salir() {
    setCerrando(true)
    await cerrarSesion()
  }

  const opciones: OpcionMenu[] = [
    { ruta: '/', texto: 'Mis envíos', corto: 'Envíos', activa: pathname === '/' || pathname.startsWith('/envios') },
  ]
  if (permisos.puedeRepartir) {
    opciones.push({ ruta: '/repartir', texto: 'Repartir', corto: 'Repartir', activa: pathname.startsWith('/repartir') })
  }
  opciones.push({
    ruta: '/notificaciones',
    texto: 'Notificaciones',
    corto: 'Avisos',
    activa: pathname.startsWith('/notificaciones'),
    contador: sinLeer,
  })
  opciones.push({
    ruta: '/cuenta',
    texto: 'Mi cuenta',
    corto: 'Cuenta',
    activa: pathname.startsWith('/cuenta') || pathname.startsWith('/ser-repartidor'),
  })
  if (usuario.rol === 'Administrador') {
    opciones.push({ ruta: '/administracion', texto: 'Administración', corto: 'Admin', activa: pathname.startsWith('/administracion') })
  }

  const contexto: ContextoInterno = permisos

  return (
    <div className="interno">
      <div className="interno__marca">
        <Logo />
      </div>
      <div className="interno__salir">
        <Boton cargando={cerrando} onClick={salir}>
          Cerrar sesión
        </Boton>
      </div>
      <nav className="interno__menu" aria-label="Principal">
        <ul>
          {opciones.map((opcion) => (
            <li key={opcion.ruta}>
              <Link to={opcion.ruta} aria-current={opcion.activa ? 'page' : undefined}>
                <span className="menu__largo">{opcion.texto}</span>
                <span className="menu__corto" aria-hidden="true">
                  {opcion.corto}
                </span>
                {opcion.contador ? (
                  <span className="menu__contador">
                    {opcion.contador > 9 ? '9+' : opcion.contador}
                    <span className="solo-lector"> sin leer</span>
                  </span>
                ) : null}
              </Link>
            </li>
          ))}
        </ul>
      </nav>
      <main className="interno__contenido">
        <div className="interno__pagina">
          <Outlet context={contexto} />
        </div>
      </main>
    </div>
  )
}
