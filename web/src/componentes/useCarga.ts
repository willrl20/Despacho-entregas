import { useCallback, useEffect, useState } from 'react'
import { mensajeDeError } from '../api/cliente'

export interface Carga<T> {
  datos: T | null
  error: string | null
  recargar: () => void
}

// Carga datos al abrir la página y cada vez que se llama a recargar(). La función debe ser estable (useCallback).
export function useCarga<T>(cargar: () => Promise<T>): Carga<T> {
  const [datos, setDatos] = useState<T | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let activo = true
    cargar()
      .then((nuevos) => {
        if (activo) {
          setDatos(nuevos)
          setError(null)
        }
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })
    return () => {
      activo = false
    }
  }, [cargar, version])

  const recargar = useCallback(() => setVersion((actual) => actual + 1), [])

  return { datos, error, recargar }
}
