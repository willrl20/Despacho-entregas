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
  repartidor?: Punto | null
  textoRepartidor?: string
  trazado?: Punto[]
  seguir?: boolean
  pantallaCompleta?: boolean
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

const MOTO_SVG =
  '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true" focusable="false">' +
  '<circle cx="5.5" cy="16.5" r="3" fill="none" stroke="currentColor" stroke-width="2"/>' +
  '<circle cx="18.5" cy="16.5" r="3" fill="none" stroke="currentColor" stroke-width="2"/>' +
  '<path d="M5.5 16.5h6l3-6h-4M14.5 10.5l4 6M14 6.5h3l1.5 4" fill="none" stroke="currentColor" ' +
  'stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>'

const ICONO_REPARTIDOR = L.divIcon({
  className: 'marcador marcador--repartidor',
  html: `<span class="marcador__moto">${MOTO_SVG}</span>`,
  iconSize: [40, 40],
  iconAnchor: [20, 20],
})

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

function SeguirRepartidor({ punto }: { punto: Punto }) {
  const mapa = useMap()

  useEffect(() => {
    mapa.setView([punto.lat, punto.lng], Math.max(mapa.getZoom(), 17), { animate: !reducirMovimiento() })
  }, [punto.lat, punto.lng, mapa])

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
  repartidor = null,
  textoRepartidor = 'Repartidor',
  trazado,
  seguir = false,
  pantallaCompleta = false,
}: PropiedadesMapaPuntos) {
  const conTrazado = trazado !== undefined && trazado.length > 1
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
    <div className={pantallaCompleta ? 'mapa mapa--completo' : 'mapa'}>
      <MapContainer {...ajuste} scrollWheelZoom={pantallaCompleta} className="mapa__lienzo">
        <TileLayer url="https://tile.openstreetmap.org/{z}/{x}/{y}.png" attribution={ATRIBUCION} maxZoom={19} />
        {!soloLectura && alTocar && <CapturaToques alTocar={alTocar} />}
        <Enfocar foco={foco} />
        {seguir && repartidor && <SeguirRepartidor punto={repartidor} />}
        {!seguir && mostrarRuta && origen && destino && <AjustarRuta origen={origen} destino={destino} />}
        {conTrazado && (
          <Polyline
            positions={trazado.map((p) => [p.lat, p.lng] as [number, number])}
            className="mapa__trazado"
          />
        )}
        {!conTrazado && mostrarRuta && origen && destino && (
          <Polyline
            positions={[
              [origen.lat, origen.lng],
              [destino.lat, destino.lng],
            ]}
            className="mapa__ruta"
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
        {repartidor && (
          <Marker
            position={[repartidor.lat, repartidor.lng]}
            icon={ICONO_REPARTIDOR}
            title={textoRepartidor}
            alt={textoRepartidor}
            keyboard={false}
            zIndexOffset={1000}
          />
        )}
      </MapContainer>
    </div>
  )
}
