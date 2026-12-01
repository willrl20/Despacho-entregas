import { useCallback } from 'react'
import { verRepartidorEnvio } from '../api/envios'
import type { EstadoEnvio } from '../api/tipos'
import '../estilos/calificaciones.css'
import '../estilos/repartidor-asignado.css'
import { formatearPromedio, textoCantidad } from '../utilidades/calificacion'
import { separarVehiculo } from '../utilidades/vehiculo'
import { IconoEstrella } from './Estrellas'
import { useCarga } from './useCarga'

function iniciales(nombre: string | null): string {
  if (!nombre) return '?'
  const palabras = nombre.split(' ').filter(Boolean)
  const primera = palabras[0]?.[0] ?? ''
  const ultima = palabras.length > 1 ? palabras[palabras.length - 1][0] : ''
  return (primera + ultima).toUpperCase()
}

const TEXTO_ESTADO: Partial<Record<EstadoEnvio, string>> = {
  Asignado: 'Va a recoger tu paquete',
  EnRuta: 'Lleva tu paquete',
  Entregado: 'Entregó tu paquete',
}

export function TarjetaRepartidor({ idEnvio, estado }: { idEnvio: number; estado: EstadoEnvio }) {
  // Se vuelve a pedir cuando cambia el estado (por ejemplo, de Pendiente a Asignado).
  const cargar = useCallback(() => verRepartidorEnvio(idEnvio), [idEnvio, estado]) // eslint-disable-line react-hooks/exhaustive-deps
  const { datos: repartidor } = useCarga(cargar)

  if (!repartidor) return null

  const vehiculo = repartidor.vehiculo ? separarVehiculo(repartidor.vehiculo) : null

  return (
    <section className="tarjeta repartidor-asignado" aria-labelledby="titulo-repartidor">
      <h2 id="titulo-repartidor">Tu repartidor</h2>
      <div className="repartidor-asignado__persona">
        <span className="repartidor-asignado__iniciales" aria-hidden="true">
          {iniciales(repartidor.nombre)}
        </span>
        <div>
          <p className="repartidor-asignado__nombre">{repartidor.nombre ?? 'Repartidor de DashGo'}</p>
          {repartidor.promedio !== null ? (
            <p className="promedio-repartidor">
              <IconoEstrella llena />
              {formatearPromedio(repartidor.promedio)}
              <span className="tarjeta__apoyo">({textoCantidad(repartidor.calificaciones)})</span>
            </p>
          ) : (
            <p className="tarjeta__apoyo">Repartidor nuevo, sin calificaciones todavía</p>
          )}
          {TEXTO_ESTADO[estado] && <p className="tarjeta__apoyo">{TEXTO_ESTADO[estado]}</p>}
        </div>
      </div>

      {vehiculo && (
        <dl className="repartidor-asignado__vehiculo">
          <div>
            <dt>Vehículo</dt>
            <dd>
              {vehiculo.descripcion}
              {vehiculo.color && `, color ${vehiculo.color.toLowerCase()}`}
            </dd>
          </div>
          {vehiculo.placa && (
            <div>
              <dt>Placa</dt>
              <dd className="repartidor-asignado__placa">{vehiculo.placa}</dd>
            </div>
          )}
        </dl>
      )}
    </section>
  )
}
