import { llamarApi } from './cliente'
import type {
  CorreoEnCola,
  EstadoCorreo,
  FilaReporteRepartidores,
  FilaReporteSolicitudes,
  RegistroAuditoria,
  RespuestaMensaje,
  RolUsuario,
  UsuarioListado,
} from './tipos'

function consulta(parametros: Record<string, string | undefined>): string {
  const limpios = Object.entries(parametros).filter((par): par is [string, string] => Boolean(par[1]))
  return limpios.length ? `?${new URLSearchParams(limpios).toString()}` : ''
}

export function listarUsuarios(): Promise<UsuarioListado[]> {
  return llamarApi<UsuarioListado[]>('/api/usuarios')
}

export function cambiarRol(id: number, rol: RolUsuario): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/usuarios/${id}/rol`, { metodo: 'PUT', cuerpo: { rol } })
}

export function desactivarUsuario(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/usuarios/${id}/desactivar`, { metodo: 'POST' })
}

export function reactivarUsuario(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/usuarios/${id}/reactivar`, { metodo: 'POST' })
}

export function forzarRestablecimiento(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/usuarios/${id}/forzar-restablecimiento`, { metodo: 'POST' })
}

export function listarCorreos(estado?: EstadoCorreo): Promise<CorreoEnCola[]> {
  return llamarApi<CorreoEnCola[]>(`/api/correos${consulta({ estado })}`)
}

export function reporteSolicitudes(desde?: string, hasta?: string): Promise<FilaReporteSolicitudes[]> {
  return llamarApi<FilaReporteSolicitudes[]>(`/api/reportes/solicitudes${consulta({ desde, hasta })}`)
}

export function reporteRepartidores(desde?: string, hasta?: string): Promise<FilaReporteRepartidores[]> {
  return llamarApi<FilaReporteRepartidores[]>(`/api/reportes/repartidores${consulta({ desde, hasta })}`)
}

export interface FiltrosAuditoria {
  usuarioId?: string
  entidad?: string
  desde?: string
  hasta?: string
}

export function listarAuditoria(filtros: FiltrosAuditoria): Promise<RegistroAuditoria[]> {
  return llamarApi<RegistroAuditoria[]>(`/api/auditoria${consulta({ ...filtros })}`)
}
