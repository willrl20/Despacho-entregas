import { useEffect, useState } from 'react'
import { direccionDePunto } from '../../api/direcciones'
import type { Punto } from '../../utilidades/geo'

interface DireccionResuelta {
  lat: number
  lng: number
  direccion: string | null
}

export interface EstadoDireccionPunto {
  cargando: boolean
  direccion: string | null
}

export function useDireccionPunto(punto: Punto | null): EstadoDireccionPunto {
  const [resuelta, setResuelta] = useState<DireccionResuelta | null>(null)
  const lat = punto?.lat ?? null
  const lng = punto?.lng ?? null

  useEffect(() => {
    if (lat === null || lng === null) return

    let activo = true
    direccionDePunto(lat, lng)
      .then((respuesta) => {
        if (activo) setResuelta({ lat, lng, direccion: respuesta.direccion })
      })
      .catch(() => {
        if (activo) setResuelta({ lat, lng, direccion: null })
      })

    return () => {
      activo = false
    }
  }, [lat, lng])

  if (lat === null || lng === null) return { cargando: false, direccion: null }
  if (resuelta && resuelta.lat === lat && resuelta.lng === lng) {
    return { cargando: false, direccion: resuelta.direccion }
  }
  return { cargando: true, direccion: null }
}
