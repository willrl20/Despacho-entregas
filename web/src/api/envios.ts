import { llamarApi } from './cliente'
import type {
  Cotizacion,
  DatosEnvio,
  EnvioCliente,
  HistorialDelEnvio,
  RepartidorDelEnvio,
  RespuestaEnvioCreado,
  RespuestaMensaje,
  SeguimientoEnvio,
} from './tipos'

export function listarMisEnvios(): Promise<EnvioCliente[]> {
  return llamarApi<EnvioCliente[]>('/api/envios/mios')
}

export function cancelarEnvio(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/envios/${id}/cancelar`, { metodo: 'POST' })
}

export function cotizarEnvio(datos: DatosEnvio): Promise<Cotizacion> {
  return llamarApi<Cotizacion>('/api/envios/cotizacion', { metodo: 'POST', cuerpo: datos })
}

export function crearEnvio(datos: DatosEnvio): Promise<RespuestaEnvioCreado> {
  return llamarApi<RespuestaEnvioCreado>('/api/envios', { metodo: 'POST', cuerpo: datos })
}

export function verSeguimiento(id: number): Promise<SeguimientoEnvio> {
  return llamarApi<SeguimientoEnvio>(`/api/envios/${id}/seguimiento`)
}

export async function verRepartidorEnvio(id: number): Promise<RepartidorDelEnvio | null> {
  const respuesta = await llamarApi<{ repartidor: RepartidorDelEnvio | null }>(`/api/envios/${id}/repartidor`)
  return respuesta.repartidor
}

export function calificarEnvio(id: number, estrellas: number, comentario: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/envios/${id}/calificacion`, {
    metodo: 'POST',
    cuerpo: { estrellas, comentario: comentario.trim() === '' ? null : comentario.trim() },
  })
}

export function verHistorialEnvio(id: number): Promise<HistorialDelEnvio> {
  return llamarApi<HistorialDelEnvio>(`/api/envios/${id}/historial`)
}
