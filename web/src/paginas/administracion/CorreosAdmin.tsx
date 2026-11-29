import { useCallback, useState } from 'react'
import { listarCorreos } from '../../api/administracion'
import type { EstadoCorreo } from '../../api/tipos'
import { Estado } from '../../componentes/Estado'
import { Mensaje } from '../../componentes/Mensaje'
import { useCarga } from '../../componentes/useCarga'
import { formatearFechaHora } from '../../utilidades/formato'

const TONO: Record<EstadoCorreo, 'exito' | 'aviso' | 'error'> = { Enviado: 'exito', Pendiente: 'aviso', Fallido: 'error' }

export function CorreosAdmin() {
  const [estado, setEstado] = useState<EstadoCorreo | ''>('')
  const cargar = useCallback(() => listarCorreos(estado || undefined), [estado])
  const { datos, error } = useCarga(cargar)

  return (
    <>
      <p className="tarjeta__apoyo">
        Los correos se envían solos cada 30 segundos. Si uno falla, se reintenta hasta 3 veces.
      </p>
      <label className="selector">
        <span>Mostrar</span>
        <select value={estado} onChange={(e) => setEstado(e.target.value as EstadoCorreo | '')}>
          <option value="">Todos</option>
          <option value="Pendiente">Pendientes</option>
          <option value="Enviado">Enviados</option>
          <option value="Fallido">Fallidos</option>
        </select>
      </label>

      <Mensaje tipo="error" texto={error} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos?.length === 0 && <p className="tarjeta__apoyo">No hay correos con ese estado.</p>}

      {datos && datos.length > 0 && (
        <ul className="lista-tarjetas lista-tarjetas--doble">
          {datos.map((correo) => (
            <li key={correo.id}>
              <div className="fila-titulo">
                <h2>{correo.asunto}</h2>
                <Estado tono={TONO[correo.estado]}>{correo.estado}</Estado>
              </div>
              <dl className="datos-cortos">
                <dt>Para</dt>
                <dd>{correo.destinatario}</dd>
                <dt>Creado</dt>
                <dd>{formatearFechaHora(correo.creadoEnUtc)}</dd>
                {correo.enviadoEnUtc && (
                  <>
                    <dt>Enviado</dt>
                    <dd>{formatearFechaHora(correo.enviadoEnUtc)}</dd>
                  </>
                )}
                <dt>Intentos</dt>
                <dd>{correo.intentos}</dd>
                {correo.ultimoError && (
                  <>
                    <dt>Error</dt>
                    <dd>{correo.ultimoError}</dd>
                  </>
                )}
              </dl>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
