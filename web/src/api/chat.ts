import { llamarApi } from './cliente'
import type { ChatEnvio, MensajeChat } from './tipos'

export function verChat(idEnvio: number, despuesDe?: number): Promise<ChatEnvio> {
  const consulta = despuesDe !== undefined ? `?despuesDe=${despuesDe}` : ''
  return llamarApi<ChatEnvio>(`/api/envios/${idEnvio}/chat${consulta}`)
}

export function enviarMensaje(idEnvio: number, texto: string): Promise<MensajeChat> {
  return llamarApi<MensajeChat>(`/api/envios/${idEnvio}/chat`, { metodo: 'POST', cuerpo: { texto } })
}
