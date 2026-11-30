import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { mensajeDeError } from '../../api/cliente'
import { aceptarEnvio, listarEnviosDisponibles } from '../../api/repartidor'
import type { EnvioDisponible } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { DialogoConfirmar } from '../../componentes/DialogoConfirmar'
import { GuiaEnvio } from '../../componentes/GuiaEnvio'
import { Mensaje } from '../../componentes/Mensaje'
import { useActualizacionAutomatica } from '../../componentes/useActualizacionAutomatica'
import { mismosDatos } from '../../utilidades/comparar'
import { numeroGuia } from '../../utilidades/formato'

interface EnvioVisible extends EnvioDisponible {
  yaNoDisponible?: boolean
}

function combinar(actuales: EnvioVisible[], nuevos: EnvioDisponible[]) {
  const porId = new Map(nuevos.map((envio) => [envio.id, envio]))
  const idsActuales = new Set(actuales.map((envio) => envio.id))

  const conservados: EnvioVisible[] = actuales.map((envio) => porId.get(envio.id) ?? { ...envio, yaNoDisponible: true })
  const agregados = nuevos.filter((envio) => !idsActuales.has(envio.id))

  return { lista: [...conservados, ...agregados], llegaron: agregados.length }
}

function textoLlegaron(cantidad: number): string {
  return cantidad === 1 ? 'Llegó 1 envío nuevo.' : `Llegaron ${cantidad} envíos nuevos.`
}

export function Disponibles() {
  const navigate = useNavigate()
  const [envios, setEnvios] = useState<EnvioVisible[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(true)
  const [recarga, setRecarga] = useState(0)
  const [llegaron, setLlegaron] = useState(0)
  const [porAceptar, setPorAceptar] = useState<number | null>(null)
  const [aceptando, setAceptando] = useState(false)
  const enviosActuales = useRef<EnvioVisible[] | null>(null)

  useEffect(() => {
    enviosActuales.current = envios
  }, [envios])

  useEffect(() => {
    let activo = true
    listarEnviosDisponibles()
      .then((lista) => {
        if (activo) {
          setEnvios(lista)
          setLlegaron(0)
          setError(null)
        }
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })
      .finally(() => {
        if (activo) setCargando(false)
      })

    return () => {
      activo = false
    }
  }, [recarga])

  const refrescar = useCallback(async () => {
    const nuevos = await listarEnviosDisponibles()
    const actuales = enviosActuales.current

    if (actuales === null) {
      setEnvios(nuevos)
      return
    }

    const { lista, llegaron: cantidad } = combinar(actuales, nuevos)
    setEnvios((previo) => (mismosDatos(previo, lista) ? previo : lista))
    if (cantidad > 0) setLlegaron((total) => total + cantidad)
    setError(null)
  }, [])

  useActualizacionAutomatica(refrescar)

  function actualizar() {
    setCargando(true)
    setRecarga((valor) => valor + 1)
  }

  async function aceptar() {
    if (porAceptar === null) return
    const id = porAceptar
    setError(null)
    setAceptando(true)
    try {
      await aceptarEnvio(id)
      navigate(`/repartir/entregas/${id}`, { state: { aviso: 'Envío aceptado' } })
    } catch (fallo) {
      setError(mensajeDeError(fallo))
      actualizar()
    } finally {
      setAceptando(false)
      setPorAceptar(null)
    }
  }

  const vacio = envios !== null && envios.length === 0

  return (
    <>
      <div className="pagina__cabecera">
        <h2>Envíos disponibles</h2>
        <Boton cargando={cargando} onClick={actualizar}>
          Actualizar
        </Boton>
      </div>

      <Mensaje tipo="error" texto={error} />
      <Mensaje tipo="exito" texto={llegaron > 0 ? textoLlegaron(llegaron) : null} />

      {vacio && (
        <section className="pagina__vacia">
          <p>No hay envíos disponibles ahora. Vuelve a mirar en un rato.</p>
        </section>
      )}

      {envios !== null && !vacio && (
        <ul className="envios__lista">
          {envios.map((envio) => (
            <li key={envio.id} className={`disponible${envio.yaNoDisponible ? ' disponible--ocupado' : ''}`}>
              <GuiaEnvio
                id={envio.id}
                estado="Pendiente"
                tamano={envio.tamano}
                distanciaKm={envio.distanciaKm}
                costo={envio.costo}
                minutosEstimados={envio.minutosEstimados}
              />
              <p className="cobro">
                {envio.metodoPago === 'Tarjeta' ? 'Paga con tarjeta' : 'Paga en efectivo'}
              </p>
              {envio.yaNoDisponible ? (
                <Boton disabled>Ya no está disponible</Boton>
              ) : (
                <Boton
                  variante="principal"
                  aria-label={`Aceptar envío ${numeroGuia(envio.id)}`}
                  onClick={() => setPorAceptar(envio.id)}
                >
                  Aceptar envío
                </Boton>
              )}
            </li>
          ))}
        </ul>
      )}

      <DialogoConfirmar
        abierto={porAceptar !== null}
        titulo={porAceptar !== null ? `¿Aceptar el envío ${numeroGuia(porAceptar)}?` : '¿Aceptar este envío?'}
        texto="Te lo asignamos y verás su ruta. Los demás repartidores ya no lo verán."
        textoConfirmar="Aceptar envío"
        textoConservar="Volver"
        confirmarPrincipal
        cargando={aceptando}
        alConfirmar={() => void aceptar()}
        alCerrar={() => setPorAceptar(null)}
      />
    </>
  )
}
