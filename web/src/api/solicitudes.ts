import { llamarApi } from './cliente'
import type { RespuestaMensaje, RespuestaSolicitud, SolicitudPermiso } from './tipos'

export function crearSolicitudPermiso(permiso: 'Repartidor' | 'Administrador'): Promise<RespuestaSolicitud> {
  return llamarApi<RespuestaSolicitud>('/api/solicitudes', {
    metodo: 'POST',
    cuerpo: { permiso },
  })
}

export function listarMisSolicitudes(): Promise<SolicitudPermiso[]> {
  return llamarApi<SolicitudPermiso[]>('/api/solicitudes/mias')
}

export function listarSolicitudesPendientes(): Promise<SolicitudPermiso[]> {
  return llamarApi<SolicitudPermiso[]>('/api/solicitudes/pendientes')
}

export function aprobarSolicitud(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/solicitudes/${id}/aprobar`, { metodo: 'POST' })
}

export function rechazarSolicitud(id: number, motivo: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/solicitudes/${id}/rechazar`, { metodo: 'POST', cuerpo: { motivo } })
}
