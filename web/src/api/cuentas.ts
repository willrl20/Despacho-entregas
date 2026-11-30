import { llamarApi } from './cliente'
import type { RespuestaMensaje } from './tipos'

export function registrarCuenta(nombre: string, correo: string, contrasena: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>('/api/cuentas/registro', {
    metodo: 'POST',
    cuerpo: { nombre, correo, contrasena },
  })
}

export function cambiarNombre(nombre: string): Promise<{ nombre: string; mensaje: string }> {
  return llamarApi<{ nombre: string; mensaje: string }>('/api/cuentas/nombre', {
    metodo: 'PUT',
    cuerpo: { nombre },
  })
}

export function activarCuenta(token: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/cuentas/activar?token=${encodeURIComponent(token)}`)
}

export function reenviarActivacion(correo: string): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>('/api/cuentas/reenviar-activacion', {
    metodo: 'POST',
    cuerpo: { correo },
  })
}
