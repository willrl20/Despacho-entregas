import { Link, Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSesion } from '../../contexto/useSesion'
import '../../estilos/paneles.css'
import '../../estilos/repartir.css'

const PESTANAS = [
  { ruta: '/administracion', texto: 'Solicitudes' },
  { ruta: '/administracion/usuarios', texto: 'Usuarios' },
  { ruta: '/administracion/reportes', texto: 'Reportes' },
  { ruta: '/administracion/correos', texto: 'Correos' },
  { ruta: '/administracion/auditoria', texto: 'Auditoría' },
]

export function PestanasAdministracion() {
  const { usuario } = useSesion()
  const { pathname } = useLocation()

  if (usuario?.rol !== 'Administrador') return <Navigate to="/" replace />

  const actual = pathname.replace(/\/$/, '')

  return (
    <>
      <h1>Administración</h1>
      <nav className="pestanas pestanas--desplazable" aria-label="Secciones de Administración">
        <ul>
          {PESTANAS.map((pestana) => (
            <li key={pestana.ruta}>
              <Link to={pestana.ruta} aria-current={actual === pestana.ruta ? 'page' : undefined}>
                {pestana.texto}
              </Link>
            </li>
          ))}
        </ul>
      </nav>
      <Outlet />
    </>
  )
}
