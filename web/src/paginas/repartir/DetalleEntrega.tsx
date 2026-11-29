import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { mensajeDeError } from '../../api/cliente'
import { listarMisEntregas, marcarEntregado, marcarRecogido, verRutaEnvio } from '../../api/repartidor'
import type { Envio, RutaEnvio } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { DialogoCodigo } from '../../componentes/DialogoCodigo'
import { GuiaEnvio } from '../../componentes/GuiaEnvio'
import { LineaEstado } from '../../componentes/LineaEstado'
import { MapaPuntos } from '../../componentes/MapaPuntos'
import { Mensaje } from '../../componentes/Mensaje'
import { useActualizacionAutomatica } from '../../componentes/useActualizacionAutomatica'
import { mismosDatos } from '../../utilidades/comparar'
import { describirDetalleDireccion } from '../../utilidades/direccion'
import { formatearMinutos, numeroGuia } from '../../utilidades/formato'
import { momentoDeCobro, textoCobro } from '../../utilidades/pago'
import { AvisoUbicacion } from './AvisoUbicacion'
import { NavegacionEnApp } from './NavegacionEnApp'
import { useCompartirUbicacion } from './useCompartirUbicacion'
import { useDireccionesEntrega } from './useDireccionesEntrega'
import { hablar } from './useNavegacion'

type Accion = 'recoger' | 'entregar'

const ACCIONES: Record<Accion, { titulo: string; texto: string; boton: string; aviso: string }> = {
  recoger: {
    titulo: '¿Marcar como recogido?',
    texto: 'Escribe el código de recogida que te da la persona que entrega el paquete.',
    boton: 'Marcar recogido',
    aviso: 'Recogido',
  },
  entregar: {
    titulo: '¿Marcar como entregado?',
    texto: 'Escribe el código de entrega que te da la persona que recibe el paquete.',
    boton: 'Marcar entregado',
    aviso: 'Entregado',
  },
}

const MENSAJE_NO_ENCONTRADA = 'No encontramos esa entrega. Vuelve a tus entregas y elige otra.'
const SIN_DIRECCION = 'Ver en el mapa'

interface Datos {
  envio: Envio | null
  ruta: RutaEnvio | null
  errorRuta: string | null
}

function enlaceComoLlegar(lat: number, lng: number): string {
  return `https://www.google.com/maps/dir/?api=1&destination=${lat},${lng}`
}

function enlaceTelefono(telefono: string): string {
  return `tel:${telefono.replace(/[^0-9+]/g, '')}`
}

export function DetalleEntrega() {
  const { id } = useParams()
  const idEnvio = Number(id)
  const ubicacion = useLocation()
  const navigate = useNavigate()
  const [datos, setDatos] = useState<Datos | null>(null)
  const [errorCarga, setErrorCarga] = useState<string | null>(null)
  const [errorCodigo, setErrorCodigo] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(() =>
    typeof ubicacion.state?.aviso === 'string' ? ubicacion.state.aviso : null,
  )
  const [recarga, setRecarga] = useState(0)
  const [pendiente, setPendiente] = useState<Accion | null>(null)
  const [procesando, setProcesando] = useState(false)
  const [navegando, setNavegando] = useState(false)
  const mapaRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (ubicacion.state?.aviso) navigate(ubicacion.pathname, { replace: true, state: null })
  }, [ubicacion.pathname, ubicacion.state, navigate])

  const obtener = useCallback(async (): Promise<Datos> => {
    const lista = await listarMisEntregas()
    const envio = lista.find((e) => e.id === idEnvio) ?? null
    let ruta: RutaEnvio | null = null
    let errorRuta: string | null = null

    if (envio && (envio.estado === 'Asignado' || envio.estado === 'EnRuta')) {
      try {
        ruta = await verRutaEnvio(idEnvio)
      } catch (fallo) {
        errorRuta = mensajeDeError(fallo)
      }
    }

    return { envio, ruta, errorRuta }
  }, [idEnvio])

  useEffect(() => {
    let activo = true
    obtener()
      .then((nuevos) => {
        if (activo) {
          setDatos(nuevos)
          setErrorCarga(null)
        }
      })
      .catch((fallo: unknown) => {
        if (activo) setErrorCarga(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [obtener, recarga])

  const refrescar = useCallback(async () => {
    const nuevos = await obtener()
    if (nuevos.errorRuta) return
    setDatos((previo) => (mismosDatos(previo, nuevos) ? previo : nuevos))
    setErrorCarga(null)
  }, [obtener])

  useActualizacionAutomatica(refrescar)

  const envio = datos?.envio ?? null
  const ruta = datos?.ruta ?? null
  const activa = envio !== null && (envio.estado === 'Asignado' || envio.estado === 'EnRuta')
  const direcciones = useDireccionesEntrega(idEnvio, activa)
  const ubicacionPropia = useCompartirUbicacion(idEnvio, activa)

  const accion: Accion | null = envio?.estado === 'Asignado' ? 'recoger' : envio?.estado === 'EnRuta' ? 'entregar' : null
  const textosAccion = ACCIONES[pendiente ?? accion ?? 'recoger']
  // Se resalta el cobro en el paso donde está el cliente (recogida si envía, entrega si recibe).
  const cobraAhora =
    envio !== null &&
    ((accion === 'recoger' && momentoDeCobro(envio.modalidad) === 'recogida') ||
      (accion === 'entregar' && momentoDeCobro(envio.modalidad) === 'entrega'))

  function abrirDialogo(destino: Accion) {
    setErrorCodigo(null)
    setPendiente(destino)
  }

  function cerrarDialogo() {
    setErrorCodigo(null)
    setPendiente(null)
  }

  async function ejecutar(codigo: string) {
    if (!pendiente) return
    setErrorCodigo(null)
    setAviso(null)
    setProcesando(true)
    try {
      if (pendiente === 'recoger') await marcarRecogido(idEnvio, codigo)
      else await marcarEntregado(idEnvio, codigo)
      setAviso(ACCIONES[pendiente].aviso)
      setRecarga((valor) => valor + 1)
      setPendiente(null)
    } catch (fallo) {
      setErrorCodigo(mensajeDeError(fallo))
    } finally {
      setProcesando(false)
    }
  }

  function empezarNavegacion() {
    // En el teléfono, la voz solo se permite si la primera frase sale de un toque del usuario.
    hablar(envio?.estado === 'Asignado' ? 'Vamos a la recogida' : 'Vamos a la entrega')
    setNavegando(true)
  }

  const salirDeNavegacion = useCallback(() => setNavegando(false), [])

  function irAlMapa() {
    const reducir = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    mapaRef.current?.scrollIntoView({ behavior: reducir ? 'auto' : 'smooth', block: 'center' })
  }

  function direccionDe(texto: string | undefined) {
    if (direcciones.cargando) return 'Buscando dirección...'
    if (texto) return texto
    return (
      <Boton variante="texto" onClick={irAlMapa}>
        {SIN_DIRECCION}
      </Boton>
    )
  }

  const noExiste = datos !== null && envio === null

  return (
    <>
      <div className="pagina__cabecera">
        <h1>{Number.isInteger(idEnvio) ? `Entrega ${numeroGuia(idEnvio)}` : 'Entrega'}</h1>
        <Link className="boton boton--texto" to="/repartir/mis-entregas">
          Volver a mis entregas
        </Link>
      </div>

      <Mensaje tipo="exito" texto={aviso} />
      <Mensaje
        tipo="error"
        texto={errorCarga ?? datos?.errorRuta ?? (noExiste ? MENSAJE_NO_ENCONTRADA : null)}
      />

      {datos === null && errorCarga === null && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {envio && (
        <div className="detalle">
          <GuiaEnvio
            id={envio.id}
            estado={envio.estado}
            tamano={envio.tamano}
            distanciaKm={envio.distanciaKm}
            costo={envio.costo}
            descripcion={envio.descripcionPaquete}
            minutosEstimados={envio.minutosEstimados}
          />

          <section className="tarjeta" aria-labelledby="titulo-progreso-entrega">
            <h2 id="titulo-progreso-entrega">Estado de la entrega</h2>
            <LineaEstado estado={envio.estado} />
            <AvisoUbicacion ubicacion={ubicacionPropia} />
            {activa && (
              <p className={`cobro cobro--destacado${cobraAhora ? ' cobro--ahora' : ''}`}>
                {textoCobro(envio.metodoPago, envio.modalidad, envio.costo)}
              </p>
            )}
            {accion && (
              <div className="acciones-entrega">
                <Boton variante="principal" onClick={() => abrirDialogo(accion)}>
                  {ACCIONES[accion].boton}
                </Boton>
              </div>
            )}
          </section>

          {!activa && <p className="tarjeta__apoyo">Esta entrega ya terminó, así que no mostramos la ruta.</p>}

          {ruta && (
            <>
              <section className="detalle__mapa" aria-labelledby="titulo-mapa-entrega">
                <h2 id="titulo-mapa-entrega">Ruta</h2>
                <Boton variante="principal" onClick={empezarNavegacion}>
                  Navegar en DashGo
                </Boton>
                <div ref={mapaRef}>
                  <MapaPuntos
                    soloLectura
                    origen={{ lat: ruta.origenLatitud, lng: ruta.origenLongitud }}
                    destino={{ lat: ruta.destinoLatitud, lng: ruta.destinoLongitud }}
                    repartidor={ubicacionPropia.posicion}
                    textoRepartidor="Tú"
                  />
                </div>
              </section>

              <div className="detalle__puntos">
                <section className="punto" aria-label="Recogida">
                  <h3 className="punto__titulo">
                    <span className="leyenda__punto leyenda__punto--recogida" aria-hidden="true">
                      1
                    </span>
                    Recogida
                  </h3>
                  <div className="punto__direccion">{direccionDe(direcciones.direcciones?.direccionOrigen)}</div>
                  <p className="punto__referencia">
                    {describirDetalleDireccion({
                      tipoLugar: ruta.origenTipoLugar,
                      edificio: ruta.origenEdificio,
                      piso: ruta.origenPiso,
                      apartamento: ruta.origenApartamento,
                      indicaciones: ruta.origenIndicaciones,
                    })}
                  </p>
                  {ruta.origenReferencia && <p className="punto__referencia">Referencia: {ruta.origenReferencia}</p>}
                  <div className="punto__enlaces">
                    <a
                      className="boton boton--secundario"
                      href={enlaceComoLlegar(ruta.origenLatitud, ruta.origenLongitud)}
                      target="_blank"
                      rel="noopener noreferrer"
                    >
                      Cómo llegar a la recogida
                      <span className="solo-lector"> (se abre en una pestaña nueva)</span>
                    </a>
                  </div>
                </section>

                <section className="punto" aria-label="Entrega">
                  <h3 className="punto__titulo">
                    <span className="leyenda__punto leyenda__punto--entrega" aria-hidden="true">
                      2
                    </span>
                    Entrega
                  </h3>
                  <div className="punto__direccion">{direccionDe(direcciones.direcciones?.direccionDestino)}</div>
                  <p className="punto__referencia">
                    {describirDetalleDireccion({
                      tipoLugar: ruta.destinoTipoLugar,
                      edificio: ruta.destinoEdificio,
                      piso: ruta.destinoPiso,
                      apartamento: ruta.destinoApartamento,
                      indicaciones: ruta.destinoIndicaciones,
                    })}
                  </p>
                  {ruta.destinoReferencia && <p className="punto__referencia">Referencia: {ruta.destinoReferencia}</p>}
                  <div className="punto__enlaces">
                    <a
                      className="boton boton--secundario"
                      href={enlaceComoLlegar(ruta.destinoLatitud, ruta.destinoLongitud)}
                      target="_blank"
                      rel="noopener noreferrer"
                    >
                      Cómo llegar a la entrega
                      <span className="solo-lector"> (se abre en una pestaña nueva)</span>
                    </a>
                  </div>
                </section>
              </div>

              <p className="aviso-salida">
                Si abres Google Maps, el cliente deja de ver tu ubicación hasta que vuelvas a DashGo.
              </p>

              <section className="tarjeta" aria-labelledby="titulo-paquete-entrega">
                <h2 id="titulo-paquete-entrega">Paquete y contacto</h2>
                <dl className="detalle__datos">
                  <dt>Paquete</dt>
                  <dd>{ruta.descripcionPaquete}</dd>
                  <dt>Viaje estimado</dt>
                  <dd>{formatearMinutos(envio.minutosEstimados)}</dd>
                  <dt>Contacto</dt>
                  <dd>{ruta.contactoNombre}</dd>
                  <dt>Teléfono</dt>
                  <dd>
                    <a className="enlace-telefono" href={enlaceTelefono(ruta.contactoTelefono)}>
                      {ruta.contactoTelefono}
                    </a>
                  </dd>
                </dl>
              </section>
            </>
          )}
        </div>
      )}

      {navegando && activa && envio && ruta && accion && (
        <NavegacionEnApp
          idEnvio={idEnvio}
          estado={envio.estado}
          ubicacion={ubicacionPropia}
          recogida={{ lat: ruta.origenLatitud, lng: ruta.origenLongitud }}
          entrega={{ lat: ruta.destinoLatitud, lng: ruta.destinoLongitud }}
          textoAccion={ACCIONES[accion].boton}
          cobro={cobraAhora ? textoCobro(envio.metodoPago, envio.modalidad, envio.costo) : null}
          alAccion={() => abrirDialogo(accion)}
          alSalir={salirDeNavegacion}
        />
      )}

      <DialogoCodigo
        abierto={pendiente !== null}
        titulo={textosAccion.titulo}
        texto={textosAccion.texto}
        error={errorCodigo}
        cargando={procesando}
        alConfirmar={(codigo) => void ejecutar(codigo)}
        alCerrar={cerrarDialogo}
      />
    </>
  )
}
