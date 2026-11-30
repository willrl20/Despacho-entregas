import { useEffect, useState } from 'react'

const DURACION_AVISO_MS = 8000

export function useAvisoTemporal(): [string | null, (texto: string | null) => void] {
  const [aviso, setAviso] = useState<string | null>(null)

  useEffect(() => {
    if (aviso === null) return
    const temporizador = window.setTimeout(() => setAviso(null), DURACION_AVISO_MS)
    return () => window.clearTimeout(temporizador)
  }, [aviso])

  return [aviso, setAviso]
}
