import type { Envio, EstadoEnvio } from '../api/tipos'
import { numeroGuia } from './formato'

export function avisoDeCambio(anterior: EstadoEnvio, nuevo: EstadoEnvio, numero?: string): string | null {
  if (anterior === nuevo) return null

  const sujeto = numero ? `Tu envío ${numero}` : 'Tu envío'
  if (nuevo === 'Asignado') return `${sujeto} fue aceptado`
  if (nuevo === 'EnRuta') return `${sujeto} va en camino`
  if (nuevo === 'Entregado') return `${sujeto} fue entregado`
  return null
}

export function avisoDeLista(anteriores: ReadonlyMap<number, EstadoEnvio>, lista: Envio[]): string | null {
  let aviso: string | null = null
  for (const envio of lista) {
    const antes = anteriores.get(envio.id)
    if (antes === undefined) continue
    aviso = avisoDeCambio(antes, envio.estado, numeroGuia(envio.id)) ?? aviso
  }
  return aviso
}
