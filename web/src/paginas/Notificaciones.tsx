import { useCallback, useState } from 'react'
import { mensajeDeError } from '../api/cliente'
import { listarNotificaciones, marcarNotificacionLeida } from '../api/notificaciones'
import type { Notificacion } from '../api/tipos'
import { Boton } from '../componentes/Boton'
import { Mensaje } from '../componentes/Mensaje'
import { avisarCambioDeAvisos } from '../componentes/useAvisosSinLeer'
import { useCarga } from '../componentes/useCarga'
import '../estilos/paneles.css'
import { formatearFechaHora } from '../utilidades/formato'

export function Notificaciones() {
  const cargar = useCallback(() => listarNotificaciones(), [])
  const { datos, error, recargar } = useCarga(cargar)
  const [errorAccion, setErrorAccion] = useState<string | null>(null)
  const [marcando, setMarcando] = useState<number | 'todas' | null>(null)

  const sinLeer = datos?.filter((n) => !n.leida) ?? []

  async function marcar(ids: number[], cual: number | 'todas') {
    setErrorAccion(null)
    setMarcando(cual)
    try {
      for (const id of ids) await marcarNotificacionLeida(id)
      recargar()
      avisarCambioDeAvisos()
    } catch (fallo) {
      setErrorAccion(mensajeDeError(fallo))
    } finally {
      setMarcando(null)
    }
  }

  return (
    <>
      <div className="pagina__cabecera">
        <h1>Notificaciones</h1>
        {sinLeer.length > 1 && (
          <Boton
            cargando={marcando === 'todas'}
            onClick={() => marcar(sinLeer.map((n) => n.id), 'todas')}
          >
            Marcar todas como leídas
          </Boton>
        )}
      </div>

      <Mensaje tipo="error" texto={error ?? errorAccion} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos?.length === 0 && (
        <section className="pagina__vacia">
          <p>No tienes notificaciones. Aquí te avisamos cuando acepten o entreguen tus envíos y cuando revisen tus solicitudes.</p>
        </section>
      )}

      {datos && datos.length > 0 && (
        <ul className="lista-tarjetas">
          {datos.map((notificacion: Notificacion) => (
            <li key={notificacion.id} className={notificacion.leida ? undefined : 'no-leida'}>
              <div className="fila-titulo">
                <h2>
                  {!notificacion.leida && <span className="punto-nuevo" aria-hidden="true" />}
                  {notificacion.titulo}
                  {!notificacion.leida && <span className="solo-lector"> (sin leer)</span>}
                </h2>
                <span className="tarjeta__apoyo">{formatearFechaHora(notificacion.creadaEnUtc)}</span>
              </div>
              <p>{notificacion.mensaje}</p>
              {!notificacion.leida && (
                <div className="acciones-fila">
                  <Boton
                    variante="texto"
                    cargando={marcando === notificacion.id}
                    onClick={() => marcar([notificacion.id], notificacion.id)}
                  >
                    Marcar como leída
                  </Boton>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
