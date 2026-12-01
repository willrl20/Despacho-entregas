import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { mensajeDeError } from '../api/cliente'
import { cancelarEnvio, listarMisEnvios } from '../api/envios'
import type { EnvioCliente, EstadoEnvio } from '../api/tipos'
import { Boton } from '../componentes/Boton'
import { CalificarEnvio } from '../componentes/CalificarEnvio'
import { TarjetaCodigos } from '../componentes/TarjetaCodigos'
import { TarjetaRepartidor } from '../componentes/TarjetaRepartidor'
import { DialogoConfirmar } from '../componentes/DialogoConfirmar'
import { GuiaEnvio } from '../componentes/GuiaEnvio'
import { HistorialEnvio } from '../componentes/HistorialEnvio'
import { ChatEnvio } from '../componentes/ChatEnvio'
import { LineaEstado } from '../componentes/LineaEstado'
import { MapaSeguimiento } from '../componentes/MapaSeguimiento'
import { Mensaje } from '../componentes/Mensaje'
import { useActualizacionAutomatica } from '../componentes/useActualizacionAutomatica'
import { avisoDeCambio } from '../utilidades/avisosEnvio'
import { mismosDatos } from '../utilidades/comparar'
import { formatearFecha, formatearMinutos, formatearPrecio, numeroGuia } from '../utilidades/formato'
import { nombreMetodoPago, textoPagoCliente } from '../utilidades/pago'

const MENSAJE_NO_ENCONTRADO = 'No encontramos ese envío. Vuelve a tus envíos y elige otro.'

export function DetalleEnvio() {
  const { id } = useParams()
  const idEnvio = Number(id)
  const [envios, setEnvios] = useState<EnvioCliente[] | null>(null)
  const [recarga, setRecarga] = useState(0)
  const [errorCarga, setErrorCarga] = useState<string | null>(null)
  const [errorCancelar, setErrorCancelar] = useState<string | null>(null)
  const [exito, setExito] = useState<string | null>(null)
  const [confirmando, setConfirmando] = useState(false)
  const [cancelando, setCancelando] = useState(false)
  const estadoPrevio = useRef<EstadoEnvio | null>(null)

  const aplicar = useCallback(
    (lista: EnvioCliente[], conAviso: boolean) => {
      const actual = lista.find((e) => e.id === idEnvio)

      if (conAviso && actual && estadoPrevio.current) {
        const aviso = avisoDeCambio(estadoPrevio.current, actual.estado)
        if (aviso) setExito(aviso)
      }

      estadoPrevio.current = actual?.estado ?? null
      setEnvios((previo) => (mismosDatos(previo, lista) ? previo : lista))
      setErrorCarga(null)
    },
    [idEnvio],
  )

  useEffect(() => {
    let activo = true
    listarMisEnvios()
      .then((lista) => {
        if (activo) aplicar(lista, false)
      })
      .catch((fallo: unknown) => {
        if (activo) setErrorCarga(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [aplicar, recarga])

  const refrescar = useCallback(async () => {
    aplicar(await listarMisEnvios(), true)
  }, [aplicar])

  useActualizacionAutomatica(refrescar)

  async function cancelar() {
    setErrorCancelar(null)
    setExito(null)
    setCancelando(true)
    try {
      const respuesta = await cancelarEnvio(idEnvio)
      setExito(respuesta.mensaje)
      setRecarga((valor) => valor + 1)
    } catch (fallo) {
      setErrorCancelar(mensajeDeError(fallo))
    } finally {
      setCancelando(false)
      setConfirmando(false)
    }
  }

  const envio = envios?.find((e) => e.id === idEnvio)
  const cargando = envios === null && errorCarga === null
  const noExiste = envios !== null && !envio
  const enCurso = envio !== undefined && (envio.estado === 'Asignado' || envio.estado === 'EnRuta')
  const puedeCancelar = envio !== undefined && (envio.estado === 'Pendiente' || envio.estado === 'Asignado')

  return (
    <>
      <div className="pagina__cabecera">
        <h1>{Number.isInteger(idEnvio) ? `Envío ${numeroGuia(idEnvio)}` : 'Envío'}</h1>
        <Link className="boton boton--texto" to="/">
          Volver a mis envíos
        </Link>
      </div>

      <Mensaje tipo="error" texto={errorCancelar ?? errorCarga ?? (noExiste ? MENSAJE_NO_ENCONTRADO : null)} />
      <Mensaje tipo="exito" texto={exito} />

      {cargando && (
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

          <section className="tarjeta" aria-labelledby="titulo-progreso">
            <h2 id="titulo-progreso">Estado del envío</h2>
            <LineaEstado estado={envio.estado} />
            <dl className="detalle__datos">
              <dt>Modalidad</dt>
              <dd>{envio.modalidad}</dd>
              <dt>Pago</dt>
              <dd>
                {formatearPrecio(envio.costo)}, {nombreMetodoPago(envio.metodoPago).toLowerCase()}
                {(envio.estado === 'Pendiente' || envio.estado === 'Asignado' || envio.estado === 'EnRuta') && (
                  <>
                    <br />
                    <span className="tarjeta__apoyo">{textoPagoCliente(envio.metodoPago)}</span>
                  </>
                )}
              </dd>
              <dt>Viaje estimado</dt>
              <dd>{formatearMinutos(envio.minutosEstimados)}</dd>
              <dt>Creado el</dt>
              <dd>{formatearFecha(envio.creadoEnUtc)}</dd>
            </dl>
          </section>

          {envio.repartidorId !== null && (enCurso || envio.estado === 'Entregado') && (
            <TarjetaRepartidor idEnvio={envio.id} estado={envio.estado} />
          )}

          {enCurso && <MapaSeguimiento idEnvio={envio.id} estado={envio.estado} />}

          {envio.repartidorId !== null && envio.estado === 'Entregado' && (
            <CalificarEnvio
              idEnvio={envio.id}
              calificacion={envio.calificacion}
              alCalificar={() => setRecarga((valor) => valor + 1)}
            />
          )}

          {envio.repartidorId !== null && (enCurso || envio.estado === 'Entregado') && (
            <ChatEnvio idEnvio={envio.id} soy="Cliente" />
          )}

          <HistorialEnvio idEnvio={envio.id} estado={envio.estado} />

          <TarjetaCodigos
            modalidad={envio.modalidad}
            estado={envio.estado}
            codigoRecogida={envio.codigoRecogida}
            codigoEntrega={envio.codigoEntrega}
          />

          {puedeCancelar && (
            <div className="pagina__acciones">
              <Boton onClick={() => setConfirmando(true)}>Cancelar envío</Boton>
            </div>
          )}
        </div>
      )}

      <DialogoConfirmar
        abierto={confirmando}
        titulo="¿Cancelar este envío?"
        texto="Si lo cancelas, el envío no se podrá reactivar. Tendrás que crear uno nuevo."
        textoConfirmar="Cancelar envío"
        textoConservar="Conservar envío"
        cargando={cancelando}
        alConfirmar={cancelar}
        alCerrar={() => setConfirmando(false)}
      />
    </>
  )
}
