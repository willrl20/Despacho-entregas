import { useCallback, useEffect, useId, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { enviarMensaje, verChat } from '../api/chat'
import { mensajeDeError } from '../api/cliente'
import type { MensajeChat } from '../api/tipos'
import '../estilos/chat.css'
import { formatearHora } from '../utilidades/formato'
import { Boton } from './Boton'
import { Mensaje } from './Mensaje'
import { useActualizacionAutomatica } from './useActualizacionAutomatica'

const LARGO_MAXIMO = 500

// Respuestas rápidas para no tener que escribir mientras se maneja o se espera.
const RAPIDAS = {
  Cliente: ['Ya estoy esperando', '¿Cuánto te falta?', 'Déjalo en la recepción'],
  Repartidor: ['Voy en camino', 'Ya llegué', 'No encuentro la dirección'],
}

interface PropiedadesChat {
  idEnvio: number
  soy: 'Cliente' | 'Repartidor'
}

// Une mensajes nuevos sin repetir: el que acabo de enviar también llega en la siguiente consulta.
function unir(actuales: MensajeChat[], nuevos: MensajeChat[]): MensajeChat[] {
  const ids = new Set(actuales.map((m) => m.id))
  const agregados = nuevos.filter((m) => !ids.has(m.id))
  return agregados.length ? [...actuales, ...agregados].sort((a, b) => a.id - b.id) : actuales
}

export function ChatEnvio({ idEnvio, soy }: PropiedadesChat) {
  const [mensajes, setMensajes] = useState<MensajeChat[] | null>(null)
  const [puedeEscribir, setPuedeEscribir] = useState(false)
  const [texto, setTexto] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const lista = useRef<HTMLOListElement>(null)
  const ultimoId = useRef<number | undefined>(undefined)
  const cargado = useRef(false)
  const idCampo = useId()
  const otro = soy === 'Cliente' ? 'el repartidor' : 'el cliente'

  useEffect(() => {
    let activo = true
    verChat(idEnvio)
      .then((chat) => {
        if (!activo) return
        cargado.current = true
        setMensajes(chat.mensajes)
        setPuedeEscribir(chat.puedeEscribir)
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })
    return () => {
      activo = false
    }
  }, [idEnvio])

  useEffect(() => {
    ultimoId.current = mensajes?.at(-1)?.id
    // Baja solo dentro de la caja del chat, sin mover la página.
    const caja = lista.current
    if (caja) caja.scrollTop = caja.scrollHeight
  }, [mensajes])

  const refrescar = useCallback(async () => {
    if (!cargado.current) return
    const chat = await verChat(idEnvio, ultimoId.current)
    setPuedeEscribir(chat.puedeEscribir)
    setMensajes((actuales) => unir(actuales ?? [], chat.mensajes))
  }, [idEnvio])

  useActualizacionAutomatica(refrescar, 5000)

  async function enviar(contenido: string) {
    const limpio = contenido.trim()
    if (limpio === '' || enviando) return
    setError(null)
    setEnviando(true)
    try {
      const guardado = await enviarMensaje(idEnvio, limpio)
      setMensajes((actuales) => unir(actuales ?? [], [guardado]))
      setTexto('')
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setEnviando(false)
    }
  }

  function alEnviar(evento: FormEvent) {
    evento.preventDefault()
    void enviar(texto)
  }

  // Enter envía; Shift + Enter hace un salto de línea.
  function alPresionar(evento: KeyboardEvent<HTMLTextAreaElement>) {
    if (evento.key === 'Enter' && !evento.shiftKey) {
      evento.preventDefault()
      void enviar(texto)
    }
  }

  return (
    <section className="tarjeta chat" aria-labelledby={`${idCampo}-titulo`}>
      <h2 id={`${idCampo}-titulo`}>Chat con {otro}</h2>

      {mensajes === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {mensajes !== null && (
        <ol ref={lista} className="chat__lista" aria-live="polite" aria-label="Mensajes">
          {mensajes.length === 0 && <li className="chat__vacio">Todavía no hay mensajes. Escribe si necesitas coordinar algo.</li>}
          {mensajes.map((mensaje) => (
            <li key={mensaje.id} className={`chat__mensaje${mensaje.esMio ? ' chat__mensaje--mio' : ''}`}>
              <span className="solo-lector">{mensaje.esMio ? 'Tú' : mensaje.autor}: </span>
              <p className="chat__texto">{mensaje.texto}</p>
              <span className="chat__hora">{formatearHora(mensaje.enviadoEnUtc)}</span>
            </li>
          ))}
        </ol>
      )}

      <Mensaje tipo="error" texto={error} />

      {mensajes !== null && puedeEscribir && (
        <>
          <div className="chat__rapidas" aria-label="Respuestas rápidas">
            {RAPIDAS[soy].map((rapida) => (
              <button key={rapida} type="button" className="chat__rapida" disabled={enviando} onClick={() => void enviar(rapida)}>
                {rapida}
              </button>
            ))}
          </div>
          <form className="chat__formulario" onSubmit={alEnviar}>
            <label htmlFor={idCampo} className="solo-lector">
              Mensaje para {otro}
            </label>
            <textarea
              id={idCampo}
              className="chat__campo"
              rows={1}
              maxLength={LARGO_MAXIMO}
              placeholder="Escribe un mensaje"
              value={texto}
              onChange={(e) => setTexto(e.target.value)}
              onKeyDown={alPresionar}
            />
            <Boton type="submit" variante="principal" cargando={enviando} disabled={texto.trim() === ''}>
              Enviar
            </Boton>
          </form>
        </>
      )}

      {mensajes !== null && !puedeEscribir && (
        <p className="tarjeta__apoyo">El envío terminó. La conversación queda guardada para consultarla.</p>
      )}
    </section>
  )
}
