import { useCallback, useEffect, useState } from 'react'
import { mensajeDeError } from '../api/cliente'
import { verSeguimiento } from '../api/envios'
import type { PuntoSeguimiento, SeguimientoEnvio } from '../api/tipos'
import '../estilos/seguimiento.css'
import { mismosDatos } from '../utilidades/comparar'
import { formatearDistancia, formatearMinutos } from '../utilidades/formato'
import type { Punto } from '../utilidades/geo'
import { MapaPuntos } from './MapaPuntos'
import { Mensaje } from './Mensaje'
import { useActualizacionAutomatica } from './useActualizacionAutomatica'

const SEGUNDOS_UBICACION_VIEJA = 120

function aPunto(punto: PuntoSeguimiento | null): Punto | null {
  return punto ? { lat: punto.latitud, lng: punto.longitud } : null
}

function haceCuanto(segundos: number): string {
  const minutos = Math.round(segundos / 60)
  if (minutos < 60) return `hace ${minutos} min`
  const horas = Math.floor(minutos / 60)
  return horas === 1 ? 'hace más de 1 hora' : `hace más de ${horas} horas`
}

function textoLlegada(seguimiento: SeguimientoEnvio): string | null {
  if (seguimiento.minutosRestantes === null) return null
  const destino = seguimiento.estado === 'Asignado' ? 'Llega a recoger tu paquete en' : 'Llega en'
  const distancia =
    seguimiento.distanciaRestanteKm !== null ? ` (a ${formatearDistancia(seguimiento.distanciaRestanteKm)})` : ''
  return `${destino} ${formatearMinutos(seguimiento.minutosRestantes)}${distancia}`
}

export function MapaSeguimiento({ idEnvio, estado }: { idEnvio: number; estado: string }) {
  const [seguimiento, setSeguimiento] = useState<SeguimientoEnvio | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let activo = true
    verSeguimiento(idEnvio)
      .then((datos) => {
        if (activo) {
          setSeguimiento(datos)
          setError(null)
        }
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [idEnvio, estado])

  const refrescar = useCallback(async () => {
    const datos = await verSeguimiento(idEnvio)
    setSeguimiento((previo) => (mismosDatos(previo, datos) ? previo : datos))
    setError(null)
  }, [idEnvio])

  useActualizacionAutomatica(refrescar)

  if (seguimiento === null) {
    return (
      <section className="tarjeta seguimiento" aria-labelledby="titulo-seguimiento">
        <h2 id="titulo-seguimiento">Dónde va tu repartidor</h2>
        <Mensaje tipo="error" texto={error} />
        {!error && (
          <p role="status" className="tarjeta__apoyo">
            Cargando el mapa...
          </p>
        )}
      </section>
    )
  }

  if (!seguimiento.enCurso) return null

  const repartidor = aPunto(seguimiento.ubicacion)
  const segundos = seguimiento.segundosDesdeActualizacion
  const vieja = segundos !== null && segundos > SEGUNDOS_UBICACION_VIEJA
  const llegada = textoLlegada(seguimiento)
  const titulo = seguimiento.estado === 'Asignado' ? 'Tu repartidor va a recoger tu paquete' : 'Tu paquete va en camino'

  return (
    <section className="tarjeta seguimiento" aria-labelledby="titulo-seguimiento">
      <h2 id="titulo-seguimiento">{titulo}</h2>

      <div className="seguimiento__resumen" aria-live="polite">
        {repartidor === null ? (
          <p className="seguimiento__nota">
            Esperando la ubicación del repartidor. Aparece en el mapa cuando abra la entrega en su teléfono.
          </p>
        ) : (
          <>
            {llegada && <p className="seguimiento__llegada">{llegada}</p>}
            <p className="seguimiento__nota">
              {vieja && segundos !== null
                ? `Última ubicación ${haceCuanto(segundos)}. Puede que el repartidor esté sin señal.`
                : 'El mapa se actualiza solo cada 10 segundos.'}
            </p>
          </>
        )}
      </div>

      <Mensaje tipo="error" texto={error} />

      <MapaPuntos
        soloLectura
        origen={aPunto(seguimiento.recogida)}
        destino={aPunto(seguimiento.entrega)}
        repartidor={repartidor}
        textoRepartidor="Tu repartidor"
      />
    </section>
  )
}
