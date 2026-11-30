import { useEffect, useState } from 'react'
import { verDireccionesEnvio } from '../../api/repartidor'
import type { DireccionesEnvio } from '../../api/tipos'

interface Resultado {
  id: number
  direcciones: DireccionesEnvio | null
}

export function useDireccionesEntrega(id: number, activa: boolean) {
  const [resultado, setResultado] = useState<Resultado | null>(null)

  useEffect(() => {
    if (!activa) return

    let vigente = true
    verDireccionesEnvio(id)
      .then((direcciones) => {
        if (vigente) setResultado({ id, direcciones })
      })
      .catch(() => {
        if (vigente) setResultado({ id, direcciones: null })
      })

    return () => {
      vigente = false
    }
  }, [id, activa])

  if (!activa) return { cargando: false, direcciones: null }
  if (resultado && resultado.id === id) return { cargando: false, direcciones: resultado.direcciones }
  return { cargando: true, direcciones: null }
}
