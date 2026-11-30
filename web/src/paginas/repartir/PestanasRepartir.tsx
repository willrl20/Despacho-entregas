import { Link, Outlet, useLocation } from 'react-router-dom'
import '../../estilos/repartir.css'

export function PestanasRepartir() {
  const { pathname } = useLocation()
  const enEntregas = pathname.startsWith('/repartir/mis-entregas')

  return (
    <>
      <h1>Repartir</h1>
      <nav className="pestanas" aria-label="Secciones de Repartir">
        <ul>
          <li>
            <Link to="/repartir" aria-current={enEntregas ? undefined : 'page'}>
              Disponibles
            </Link>
          </li>
          <li>
            <Link to="/repartir/mis-entregas" aria-current={enEntregas ? 'page' : undefined}>
              Mis entregas
            </Link>
          </li>
        </ul>
      </nav>
      <Outlet />
    </>
  )
}
