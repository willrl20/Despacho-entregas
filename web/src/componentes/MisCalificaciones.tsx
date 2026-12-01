import { useCallback } from 'react'
import { verMisCalificaciones } from '../api/repartidor'
import '../estilos/calificaciones.css'
import { formatearPromedio, textoCantidad } from '../utilidades/calificacion'
import { formatearFecha, numeroGuia } from '../utilidades/formato'
import { Estrellas } from './Estrellas'
import { useCarga } from './useCarga'

// Resumen que ve el repartidor en Mis entregas.
export function MisCalificaciones() {
  const cargar = useCallback(() => verMisCalificaciones(), [])
  const { datos: resumen } = useCarga(cargar)

  if (!resumen) return null

  return (
    <section className="tarjeta mis-calificaciones" aria-labelledby="titulo-mis-calificaciones">
      <h2 id="titulo-mis-calificaciones">Tu calificación</h2>
      {resumen.promedio === null ? (
        <p className="tarjeta__apoyo">Todavía no tienes calificaciones. Los clientes te califican al recibir su paquete.</p>
      ) : (
        <>
          <div className="mis-calificaciones__promedio">
            <span className="mis-calificaciones__numero">{formatearPromedio(resumen.promedio)}</span>
            <div>
              <Estrellas valor={resumen.promedio} />
              <p className="tarjeta__apoyo">{textoCantidad(resumen.cantidad)}</p>
            </div>
          </div>
          {resumen.recientes.some((c) => c.comentario) && (
            <ul className="mis-calificaciones__comentarios">
              {resumen.recientes
                .filter((c) => c.comentario)
                .map((c) => (
                  <li key={c.envioId}>
                    <Estrellas valor={c.estrellas} />
                    <p>“{c.comentario}”</p>
                    <p className="tarjeta__apoyo">
                      Envío {numeroGuia(c.envioId)}, {formatearFecha(c.calificadoEnUtc)}
                    </p>
                  </li>
                ))}
            </ul>
          )}
        </>
      )}
    </section>
  )
}
