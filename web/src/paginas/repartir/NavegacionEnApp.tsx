import { useEffect, useRef } from 'react'
import type { EstadoEnvio } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { MapaPuntos } from '../../componentes/MapaPuntos'
import '../../estilos/navegacion.css'
import type { Punto } from '../../utilidades/geo'
import { flechaDe, textoDistancia, TIPO_LLEGADA, type Flecha } from '../../utilidades/navegacion'
import type { UbicacionCompartida } from './useCompartirUbicacion'
import { nombreLugar, puedeHablar, useNavegacion } from './useNavegacion'

interface PropiedadesNavegacion {
  idEnvio: number
  estado: EstadoEnvio
  ubicacion: UbicacionCompartida
  recogida: Punto
  entrega: Punto
  textoAccion: string
  cobro?: string | null
  alAccion: () => void
  alSalir: () => void
}

const RUTA_FLECHA = 'M12 21V6M6 11l6-6 6 6'

const GIRO: Record<Exclude<Flecha, 'vuelta' | 'rotonda' | 'llegada'>, number> = {
  recta: 0,
  izquierda: -90,
  derecha: 90,
  'leve-izquierda': -40,
  'leve-derecha': 40,
  'cerrada-izquierda': -135,
  'cerrada-derecha': 135,
}

function IconoManiobra({ flecha }: { flecha: Flecha }) {
  const comun = {
    fill: 'none',
    stroke: 'currentColor',
    strokeWidth: 2.6,
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
  }

  let dibujo
  if (flecha === 'vuelta') dibujo = <path d="M8 21V9a4 4 0 0 1 8 0v6M12 12l4 4 4-4" {...comun} />
  else if (flecha === 'rotonda')
    dibujo = (
      <>
        <circle cx="12" cy="10" r="4.5" {...comun} />
        <path d="M12 21v-6.5M16.5 10H21M18.5 7.5 21 10l-2.5 2.5" {...comun} />
      </>
    )
  else if (flecha === 'llegada')
    dibujo = (
      <>
        <path d="M12 21s-6-5.6-6-11a6 6 0 0 1 12 0c0 5.4-6 11-6 11Z" {...comun} />
        <circle cx="12" cy="10" r="2.2" {...comun} />
      </>
    )
  else dibujo = <path d={RUTA_FLECHA} {...comun} transform={`rotate(${GIRO[flecha]} 12 12)`} />

  return (
    <svg className="navegacion__icono" viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      {dibujo}
    </svg>
  )
}

function textoTiempo(minutos: number | null, metros: number | null): string | null {
  if (minutos === null || metros === null) return null
  if (minutos <= 1) return `Falta 1 min, ${textoDistancia(metros)}`
  return `Faltan unos ${minutos} min, ${textoDistancia(metros)}`
}

const AVISO_SIN_GPS: Partial<Record<UbicacionCompartida['estado'], string>> = {
  pidiendo: 'Esperando tu ubicación. Si el navegador pregunta, elige Permitir.',
  denegado: 'Sin permiso de ubicación no podemos guiarte. Actívalo en los permisos del sitio y recarga la página.',
  inseguro: 'El navegador solo da la ubicación cuando DashGo se abre con https.',
  'sin-soporte': 'Este navegador no puede darnos tu ubicación.',
  error: 'No pudimos leer tu ubicación. Revisa que la ubicación del teléfono esté encendida.',
}

function enlaceGoogleMaps(destino: Punto): string {
  return `https://www.google.com/maps/dir/?api=1&destination=${destino.lat},${destino.lng}`
}

export function NavegacionEnApp({
  idEnvio,
  estado,
  ubicacion,
  recogida,
  entrega,
  textoAccion,
  cobro = null,
  alAccion,
  alSalir,
}: PropiedadesNavegacion) {
  const nav = useNavegacion(idEnvio, estado, ubicacion.posicion, true)
  const titulo = useRef<HTMLHeadingElement>(null)
  const lugar = nombreLugar(nav.navegacion, estado)
  const destino = estado === 'Asignado' ? recogida : entrega

  useEffect(() => {
    const anterior = document.activeElement as HTMLElement | null
    const desbordamiento = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    titulo.current?.focus()

    function alPresionar(evento: KeyboardEvent) {
      if (evento.key === 'Escape' && !document.querySelector('dialog[open]')) alSalir()
    }
    document.addEventListener('keydown', alPresionar)

    return () => {
      document.body.style.overflow = desbordamiento
      document.removeEventListener('keydown', alPresionar)
      anterior?.focus()
    }
  }, [alSalir])

  const sinGps = ubicacion.estado !== 'compartiendo' ? AVISO_SIN_GPS[ubicacion.estado] : undefined
  const tiempo = nav.llego ? null : textoTiempo(nav.minutosRestantes, nav.metrosRestantes)

  let panel
  if (sinGps) {
    panel = <p className="navegacion__instruccion">{sinGps}</p>
  } else if (nav.error) {
    panel = (
      <>
        <p className="navegacion__instruccion">{nav.error}</p>
        <a className="boton boton--secundario" href={enlaceGoogleMaps(destino)} target="_blank" rel="noopener noreferrer">
          Abrir en Google Maps
          <span className="solo-lector"> (se abre en una pestaña nueva)</span>
        </a>
      </>
    )
  } else if (nav.calculando) {
    panel = <p className="navegacion__instruccion">Calculando la ruta a {lugar}...</p>
  } else if (nav.llego) {
    panel = (
      <>
        <div className="navegacion__giro">
          <IconoManiobra flecha="llegada" />
          <p className="navegacion__distancia">Llegaste a {lugar}</p>
        </div>
        {cobro && <p className="cobro cobro--ahora">{cobro}</p>}
        <Boton variante="principal" onClick={alAccion}>
          {textoAccion}
        </Boton>
      </>
    )
  } else if (nav.fueraDeRuta) {
    panel = <p className="navegacion__instruccion">Te saliste de la ruta. Recalculando...</p>
  } else if (nav.indicacion) {
    const llegada = nav.indicacion.paso.tipo === TIPO_LLEGADA
    panel = (
      <div className="navegacion__giro">
        <IconoManiobra flecha={flechaDe(nav.indicacion.paso.tipo)} />
        <div>
          <p className="navegacion__distancia">{textoDistancia(nav.indicacion.metrosHastaGiro)}</p>
          <p className="navegacion__instruccion">{llegada ? `Llegas a ${lugar}` : nav.indicacion.paso.instruccion}</p>
        </div>
      </div>
    )
  }

  return (
    <div className="navegacion" role="dialog" aria-modal="true" aria-labelledby="titulo-navegacion">
      <header className="navegacion__panel">
        <h2 id="titulo-navegacion" ref={titulo} tabIndex={-1} className="navegacion__destino">
          Rumbo a {lugar}
        </h2>
        <div className="navegacion__contenido" aria-live="polite">
          {panel}
        </div>
      </header>

      <div className="navegacion__mapa">
        <MapaPuntos
          soloLectura
          pantallaCompleta
          seguir={ubicacion.posicion !== null}
          origen={recogida}
          destino={entrega}
          repartidor={ubicacion.posicion}
          textoRepartidor="Tú"
          trazado={nav.trazado}
        />
      </div>

      <footer className="navegacion__pie">
        {tiempo && <p className="navegacion__tiempo">{tiempo}</p>}
        <div className="navegacion__botones">
          {puedeHablar() && (
            <Boton onClick={nav.cambiarVoz}>
              {nav.vozActiva ? 'Silenciar' : 'Activar voz'}
            </Boton>
          )}
          <a className="boton boton--texto" href={enlaceGoogleMaps(destino)} target="_blank" rel="noopener noreferrer">
            Google Maps
            <span className="solo-lector"> (se abre en una pestaña nueva; el cliente deja de verte)</span>
          </a>
          <Boton onClick={alSalir}>
            Salir
          </Boton>
        </div>
      </footer>
    </div>
  )
}
