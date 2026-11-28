import { useEffect, useRef } from 'react'

const INTERVALO_MS = 10000

export function useActualizacionAutomatica(actualizar: () => Promise<void>, intervaloMs: number = INTERVALO_MS) {
  const ultima = useRef(actualizar)

  useEffect(() => {
    ultima.current = actualizar
  })

  useEffect(() => {
    let activo = true
    let enCurso = false

    async function vuelta() {
      if (!activo || enCurso || document.visibilityState !== 'visible') return

      enCurso = true
      try {
        await ultima.current().catch(() => undefined)
      } finally {
        enCurso = false
      }
    }

    function alCambiarVisibilidad() {
      if (document.visibilityState === 'visible') void vuelta()
    }

    const temporizador = window.setInterval(() => void vuelta(), intervaloMs)
    document.addEventListener('visibilitychange', alCambiarVisibilidad)

    return () => {
      activo = false
      window.clearInterval(temporizador)
      document.removeEventListener('visibilitychange', alCambiarVisibilidad)
    }
  }, [intervaloMs])
}
