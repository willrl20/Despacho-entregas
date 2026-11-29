import L from 'leaflet'
import { useEffect } from 'react'
import { MapContainer, Marker, Polyline, TileLayer, useMap, useMapEvents } from 'react-leaflet'
import 'leaflet/dist/leaflet.css'
import '../estilos/mapa.css'
import type { Punto } from '../utilidades/geo'

export type CualPunto = 'origen' | 'destino'

export interface FocoMapa extends Punto {
  clave: number
}

interface PropiedadesMapaPuntos {
  origen: Punto | null
  destino: Punto | null
  alTocar?: (punto: Punto) => void
  alMover?: (cual: CualPunto, punto: Punto) => void
  foco?: FocoMapa | null
  soloLectura?: boolean
  origenMovible?: boolean
  destinoMovible?: boolean
  mostrarRuta?: boolean
}

const SANTO_DOMINGO: [number, number] = [18.4861, -69.9312]
const ATRIBUCION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'

function crearIcono(clase: string, numero: string): L.DivIcon {
  return L.divIcon({
    className: `marcador ${clase}`,
    html: `<span class="marcador__pin"><b>${numero}</b></span>`,
    iconSize: [34, 34],
    iconAnchor: [17, 41],
  })
}

const ICONO_RECOGIDA = crearIcono('marcador--recogida', '1')
const ICONO_ENTREGA = crearIcono('marcador--entrega', '2')

function reducirMovimiento(): boolean {
  return window.matchMedia('(prefers-reduced-motion: reduce)').matches
}

function CapturaToques({ alTocar }: { alTocar: (punto: Punto) => void }) {
  useMapEvents({
    click(evento) {
      const posicion = evento.latlng.wrap()
      alTocar({ lat: posicion.lat, lng: posicion.lng })
    },
  })
  return null
}

function Enfocar({ foco }: { foco: FocoMapa | null }) {
  const mapa = useMap()

  useEffect(() => {
    if (foco) mapa.setView([foco.lat, foco.lng], 16, { animate: !reducirMovimiento() })
  }, [foco, mapa])

  return null
}

function AjustarRuta({ origen, destino }: { origen: Punto; destino: Punto }) {
  const mapa = useMap()

  useEffect(() => {
    mapa.fitBounds(L.latLngBounds([origen.lat, origen.lng], [destino.lat, destino.lng]), {
      padding: [40, 40],
      animate: !reducirMovimiento(),
    })
  }, [origen.lat, origen.lng, destino.lat, destino.lng, mapa])

  return null
}

export function MapaPuntos({
  origen,
  destino,
  alTocar,
  alMover,
  foco = null,
  soloLectura = false,
  origenMovible = true,
  destinoMovible = true,
  mostrarRuta = true,
}: PropiedadesMapaPuntos) {
  const inicial = origen ?? destino
  const ajuste =
    origen && destino
      ? {
          bounds: L.latLngBounds([origen.lat, origen.lng], [destino.lat, destino.lng]),
          boundsOptions: { padding: [40, 40] as [number, number] },
        }
      : {
          center: inicial ? ([inicial.lat, inicial.lng] as [number, number]) : SANTO_DOMINGO,
          zoom: inicial ? 15 : 12,
        }

  function moverMarcador(cual: CualPunto, evento: L.LeafletEvent) {
    const posicion = (evento.target as L.Marker).getLatLng().wrap()
    alMover?.(cual, { lat: posicion.lat, lng: posicion.lng })
  }

  return (
    <div className="mapa">
      <MapContainer {...ajuste} scrollWheelZoom={false} className="mapa__lienzo">
        <TileLayer url="https://tile.openstreetmap.org/{z}/{x}/{y}.png" attribution={ATRIBUCION} maxZoom={19} />
        {!soloLectura && alTocar && <CapturaToques alTocar={alTocar} />}
        <Enfocar foco={foco} />
        {mostrarRuta && origen && destino && <AjustarRuta origen={origen} destino={destino} />}
        {mostrarRuta && origen && destino && (
          <Polyline
            positions={[
              [origen.lat, origen.lng],
              [destino.lat, destino.lng],
            ]}
            pathOptions={{ className: 'mapa__ruta' }}
          />
        )}
        {origen && (
          <Marker
            position={[origen.lat, origen.lng]}
            icon={ICONO_RECOGIDA}
            draggable={!soloLectura && origenMovible}
            title="Recogida"
            eventHandlers={{ dragend: (evento) => moverMarcador('origen', evento) }}
          />
        )}
        {destino && (
          <Marker
            position={[destino.lat, destino.lng]}
            icon={ICONO_ENTREGA}
            draggable={!soloLectura && destinoMovible}
            title="Entrega"
            eventHandlers={{ dragend: (evento) => moverMarcador('destino', evento) }}
          />
        )}
      </MapContainer>
    </div>
  )
}
