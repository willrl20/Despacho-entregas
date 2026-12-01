import { useCallback } from 'react'
import { verHistorialEnvio } from '../api/envios'
import type { EstadoEnvio } from '../api/tipos'
import '../estilos/historial-envio.css'
import { formatearFechaHora, formatearPrecio } from '../utilidades/formato'
import { useCarga } from './useCarga'

const QUE_PASO: Record<EstadoEnvio, string> = {
  Pendiente: 'Se creó el envío',
  Asignado: 'Un repartidor lo aceptó',
  EnRuta: 'El repartidor recogió el paquete',
  Entregado: 'El paquete fue entregado',
  Cancelado: 'El envío se canceló',
}

// Cada cambio de estado con su hora, y el pago cuando el envío ya se entregó.
export function HistorialEnvio({ idEnvio, estado }: { idEnvio: number; estado: EstadoEnvio }) {
  // Se vuelve a pedir cuando cambia el estado del envío.
  const cargar = useCallback(() => verHistorialEnvio(idEnvio), [idEnvio, estado]) // eslint-disable-line react-hooks/exhaustive-deps
  const { datos: historial } = useCarga(cargar)

  if (!historial || historial.pasos.length === 0) return null

  return (
    <section className="tarjeta historial-envio" aria-labelledby="titulo-historial">
      <h2 id="titulo-historial">Historial del envío</h2>
      <ol className="historial-envio__lista">
        {historial.pasos.map((paso) => (
          <li key={`${paso.estadoNuevo}-${paso.fechaUtc}`}>
            <span>{QUE_PASO[paso.estadoNuevo]}</span>
            <time className="tarjeta__apoyo" dateTime={paso.fechaUtc}>
              {formatearFechaHora(paso.fechaUtc)}
            </time>
          </li>
        ))}
      </ol>
      {historial.pago && (
        <p className="historial-envio__pago">
          Pagado {formatearPrecio(historial.pago.monto)}{' '}
          {historial.pago.metodo === 'Tarjeta' ? 'con tarjeta' : 'en efectivo'} el{' '}
          {formatearFechaHora(historial.pago.cobradoEnUtc)}
        </p>
      )}
    </section>
  )
}
