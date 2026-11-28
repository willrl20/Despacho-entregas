import { useState } from 'react'
import { Boton } from '../../componentes/Boton'
import { Campo } from '../../componentes/Campo'
import { MapaPuntos, type CualPunto, type FocoMapa } from '../../componentes/MapaPuntos'
import { Mensaje } from '../../componentes/Mensaje'
import type { Punto } from '../../utilidades/geo'
import type { FormularioEnvio } from './formulario'

interface PropiedadesPasoPuntos {
  formulario: FormularioEnvio
  cambiar: (cambios: Partial<FormularioEnvio>) => void
}

const SIN_UBICACION = 'Tu navegador no permite usar la ubicación. Toca el mapa para marcar el punto.'
const UBICACION_DENEGADA =
  'No pudimos acceder a tu ubicación. Permite el acceso en tu navegador o toca el mapa para marcar el punto.'
const UBICACION_FALLIDA = 'No pudimos obtener tu ubicación ahora. Toca el mapa para marcar el punto.'

export function PasoPuntos({ formulario, cambiar }: PropiedadesPasoPuntos) {
  const [ubicando, setUbicando] = useState(false)
  const [avisoUbicacion, setAvisoUbicacion] = useState<string | null>(null)
  const [foco, setFoco] = useState<FocoMapa | null>(null)

  const { origen, destino, modalidad } = formulario
  const esEnviar = modalidad !== 'Recibir'

  function marcar(punto: Punto) {
    if (!origen) cambiar({ origen: punto })
    else if (!destino) cambiar({ destino: punto })
  }

  function mover(cual: CualPunto, punto: Punto) {
    cambiar(cual === 'origen' ? { origen: punto } : { destino: punto })
  }

  function usarMiUbicacion() {
    setAvisoUbicacion(null)

    if (!('geolocation' in navigator)) {
      setAvisoUbicacion(SIN_UBICACION)
      return
    }

    setUbicando(true)
    navigator.geolocation.getCurrentPosition(
      (posicion) => {
        const punto = { lat: posicion.coords.latitude, lng: posicion.coords.longitude }
        cambiar(esEnviar ? { origen: punto } : { destino: punto })
        setFoco({ ...punto, clave: Date.now() })
        setUbicando(false)
      },
      (error) => {
        setAvisoUbicacion(error.code === error.PERMISSION_DENIED ? UBICACION_DENEGADA : UBICACION_FALLIDA)
        setUbicando(false)
      },
      { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 },
    )
  }

  const pista = !origen
    ? 'Toca el mapa para marcar la recogida (marcador 1).'
    : !destino
      ? 'Ahora toca el mapa para marcar la entrega (marcador 2).'
      : 'Listo. Puedes arrastrar los marcadores para ajustarlos.'

  return (
    <>
      <div className="puntos__acciones">
        <Boton cargando={ubicando} onClick={usarMiUbicacion}>
          Usar mi ubicación
        </Boton>
        {(origen || destino) && (
          <Boton variante="texto" onClick={() => cambiar({ origen: null, destino: null })}>
            Empezar de nuevo
          </Boton>
        )}
      </div>
      <p className="campo__ayuda">
        {esEnviar ? 'Tu ubicación se usará como punto de recogida.' : 'Tu ubicación se usará como punto de entrega.'}
      </p>
      <Mensaje tipo="error" texto={avisoUbicacion} />

      <p className="puntos__pista" role="status">
        {pista}
      </p>

      <MapaPuntos origen={origen} destino={destino} alTocar={marcar} alMover={mover} foco={foco} />

      <ul className="leyenda">
        <li>
          <span className="leyenda__punto leyenda__punto--recogida" aria-hidden="true">
            1
          </span>
          Recogida
        </li>
        <li>
          <span className="leyenda__punto leyenda__punto--entrega" aria-hidden="true">
            2
          </span>
          Entrega
        </li>
      </ul>

      <Campo
        etiqueta="Referencia de la recogida (opcional)"
        name="origenReferencia"
        maxLength={200}
        placeholder="Casa con portón negro"
        value={formulario.origenReferencia}
        onChange={(evento) => cambiar({ origenReferencia: evento.target.value })}
      />
      <Campo
        etiqueta="Referencia de la entrega (opcional)"
        name="destinoReferencia"
        maxLength={200}
        placeholder="Oficina en el segundo piso"
        value={formulario.destinoReferencia}
        onChange={(evento) => cambiar({ destinoReferencia: evento.target.value })}
      />
    </>
  )
}
