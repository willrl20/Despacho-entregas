import type { ReactNode } from 'react'

interface PropiedadesEstado {
  tono: 'exito' | 'aviso' | 'error' | 'neutro'
  children: ReactNode
}

// Etiqueta corta para el estado de algo (Pendiente, Aprobada, Desactivado...).
export function Estado({ tono, children }: PropiedadesEstado) {
  return <span className={`estado estado--${tono}`}>{children}</span>
}
