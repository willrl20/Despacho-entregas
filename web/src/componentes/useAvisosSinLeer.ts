import { useCallback, useEffect, useState } from 'react'
import { listarNotificaciones } from '../api/notificaciones'
import { useActualizacionAutomatica } from './useActualizacionAutomatica'

export const EVENTO_AVISOS = 'dashgo:avisos'

// Avisa al menú que cambió la cantidad de avisos sin leer (por ejemplo, al marcarlos como leídos).
export function avisarCambioDeAvisos() {
  window.dispatchEvent(new Event(EVENTO_AVISOS))
}

export function useAvisosSinLeer(activo: boolean): number {
  const [cantidad, setCantidad] = useState(0)

  const refrescar = useCallback(async () => {
    if (!activo) return
    const sinLeer = await listarNotificaciones(true)
    setCantidad(sinLeer.length)
  }, [activo])

  useEffect(() => {
    let vigente = true
    const cargar = () => {
      if (!activo) return
      listarNotificaciones(true)
        .then((sinLeer) => {
          if (vigente) setCantidad(sinLeer.length)
        })
        .catch(() => {
          // Si falla, el número se queda como estaba hasta la próxima vuelta.
        })
    }
    cargar()
    window.addEventListener(EVENTO_AVISOS, cargar)
    return () => {
      vigente = false
      window.removeEventListener(EVENTO_AVISOS, cargar)
    }
  }, [activo])

  useActualizacionAutomatica(refrescar, 30000)

  return activo ? cantidad : 0
}
