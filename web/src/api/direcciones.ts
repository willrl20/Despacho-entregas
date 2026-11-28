import { llamarApi } from './cliente'
import type { LugarEncontrado } from './tipos'

export function buscarDirecciones(texto: string): Promise<LugarEncontrado[]> {
  return llamarApi<LugarEncontrado[]>(`/api/direcciones/buscar?texto=${encodeURIComponent(texto)}`)
}

export function direccionDePunto(latitud: number, longitud: number): Promise<{ direccion: string }> {
  return llamarApi<{ direccion: string }>(
    `/api/direcciones/punto?latitud=${latitud.toFixed(6)}&longitud=${longitud.toFixed(6)}`,
  )
}
