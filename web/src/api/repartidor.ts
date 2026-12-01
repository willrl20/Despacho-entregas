import { llamarApi } from './cliente'
import type {
  DireccionesEnvio,
  Envio,
  EnvioDisponible,
  NavegacionEnvio,
  RespuestaMensaje,
  ResumenCalificaciones,
  RutaEnvio,
} from './tipos'

export async function tienePermisoRepartidor(): Promise<boolean> {
  try {
    await llamarApi('/api/repartidor/envios-disponibles')
    return true
  } catch {
    return false
  }
}

export function listarEnviosDisponibles(): Promise<EnvioDisponible[]> {
  return llamarApi<EnvioDisponible[]>('/api/repartidor/envios-disponibles')
}

export function listarMisEntregas(): Promise<Envio[]> {
  return llamarApi<Envio[]>('/api/repartidor/mis-entregas')
}

export function aceptarEnvio(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/repartidor/envios/${id}/aceptar`, { metodo: 'POST' })
}

export function verRutaEnvio(id: number): Promise<RutaEnvio> {
  return llamarApi<RutaEnvio>(`/api/repartidor/envios/${id}/ruta`)
}

export function verDireccionesEnvio(id: number): Promise<DireccionesEnvio> {
  return llamarApi<DireccionesEnvio>(`/api/repartidor/envios/${id}/direcciones`)
}

export function marcarRecogido(id: number, codigo: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/repartidor/envios/${id}/recoger`, { metodo: 'POST', cuerpo: { codigo } })
}

export function marcarEntregado(id: number, codigo: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/repartidor/envios/${id}/entregar`, { metodo: 'POST', cuerpo: { codigo } })
}

export function actualizarUbicacion(id: number, latitud: number, longitud: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/repartidor/envios/${id}/ubicacion`, {
    metodo: 'POST',
    cuerpo: { latitud, longitud },
  })
}

export function verNavegacion(id: number, latitud: number, longitud: number): Promise<NavegacionEnvio> {
  const consulta = new URLSearchParams({ latitud: String(latitud), longitud: String(longitud) })
  return llamarApi<NavegacionEnvio>(`/api/repartidor/envios/${id}/navegacion?${consulta.toString()}`)
}

export function verMisCalificaciones(): Promise<ResumenCalificaciones> {
  return llamarApi<ResumenCalificaciones>('/api/repartidor/calificaciones')
}
