import { descargarArchivo, llamarApi, type ArchivoDescargado } from './cliente'
import type { Documento, RespuestaMensaje } from './tipos'

export function listarDocumentos(): Promise<Documento[]> {
  return llamarApi<Documento[]>('/api/documentos')
}

export function subirDocumento(archivo: File, nombre: string): Promise<{ id: number; mensaje: string }> {
  const datos = new FormData()
  datos.append('archivo', archivo, nombre)
  return llamarApi<{ id: number; mensaje: string }>('/api/documentos', { metodo: 'POST', cuerpo: datos })
}

export function eliminarDocumento(id: number): Promise<RespuestaMensaje> {
  return llamarApi<RespuestaMensaje>(`/api/documentos/${id}`, { metodo: 'DELETE' })
}

export function descargarDocumento(documento: Documento): Promise<ArchivoDescargado> {
  return descargarArchivo(`/api/documentos/${documento.id}/descargar`, documento.nombre)
}
