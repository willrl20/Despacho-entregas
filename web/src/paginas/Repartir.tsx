import { Navigate, Outlet } from 'react-router-dom'
import { useContextoInterno } from '../componentes/contextoInterno'

export function Repartir() {
  const { puedeRepartir, cargandoPermisos } = useContextoInterno()

  if (cargandoPermisos) {
    return (
      <p role="status" className="tarjeta__apoyo">
        Cargando...
      </p>
    )
  }

  if (!puedeRepartir) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}
