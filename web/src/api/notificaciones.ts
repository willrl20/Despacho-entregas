import { llamarApi } from './cliente'
import type { Notificacion, RespuestaMensaje } from './tipos'

export function listarNotificaciones(soloNoLeidas = false): Promise<Notificacion[]> {
  return llamarApi<Notificacion[]>(`/api/notificaciones${soloNoLeidas ? '?soloNoLeidas=true' : ''}`)
}

export function marcarNotificacionLeida(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/notificaciones/${id}/leida`, { metodo: 'POST' })
}

export async function verPreferenciaCorreo(): Promise<boolean> {
  return (await llamarApi<{ correo: boolean }>('/api/notificaciones/preferencias')).correo
}

export async function cambiarPreferenciaCorreo(correo: boolean): Promise<boolean> {
  return (await llamarApi<{ correo: boolean }>('/api/notificaciones/preferencias', { metodo: 'PUT', cuerpo: { correo } })).correo
}
