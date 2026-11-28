import { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { mensajeDeError } from '../api/cliente'
import { listarMisEnvios } from '../api/envios'
import type { Envio, EstadoEnvio } from '../api/tipos'
import { useContextoInterno } from '../componentes/contextoInterno'
import { GuiaEnvio } from '../componentes/GuiaEnvio'
import { Mensaje } from '../componentes/Mensaje'
import { TarjetaPermisoRepartidor } from '../componentes/TarjetaPermisoRepartidor'
import { useActualizacionAutomatica } from '../componentes/useActualizacionAutomatica'
import { useAvisoTemporal } from '../componentes/useAvisoTemporal'
import { leerEleccionUso } from '../contexto/eleccionUso'
import { avisoDeLista } from '../utilidades/avisosEnvio'
import { mismosDatos } from '../utilidades/comparar'

function masNuevoPrimero(envios: Envio[]): Envio[] {
  return [...envios].sort((a, b) => new Date(b.creadoEnUtc).getTime() - new Date(a.creadoEnUtc).getTime() || b.id - a.id)
}

export function MisEnvios() {
  const { puedeRepartir, cargandoPermisos } = useContextoInterno()
  const [envios, setEnvios] = useState<Envio[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [quiereRepartir] = useState(() => leerEleccionUso() === 'repartidor')
  const estados = useRef<ReadonlyMap<number, EstadoEnvio>>(new Map())
  const [aviso, setAviso] = useAvisoTemporal()

  const aplicar = useCallback(
    (lista: Envio[]) => {
      const nuevoAviso = avisoDeLista(estados.current, lista)
      estados.current = new Map(lista.map((envio) => [envio.id, envio.estado]))
      if (nuevoAviso) setAviso(nuevoAviso)
      const ordenada = masNuevoPrimero(lista)
      setEnvios((actual) => (mismosDatos(actual, ordenada) ? actual : ordenada))
      setError(null)
    },
    [setAviso],
  )

  useEffect(() => {
    let activo = true
    listarMisEnvios()
      .then((lista) => {
        if (activo) aplicar(lista)
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [aplicar])

  const refrescar = useCallback(async () => {
    aplicar(await listarMisEnvios())
  }, [aplicar])

  useActualizacionAutomatica(refrescar)

  const cargando = envios === null && error === null
  const vacio = envios !== null && envios.length === 0

  return (
    <>
      <div className="pagina__cabecera">
        <h1>Mis envíos</h1>
        {envios !== null && !vacio && (
          <Link className="boton boton--principal" to="/envios/nuevo">
            Crear envío
          </Link>
        )}
      </div>

      {quiereRepartir && !cargandoPermisos && !puedeRepartir && <TarjetaPermisoRepartidor />}

      <Mensaje tipo="exito" texto={aviso} />
      <Mensaje tipo="error" texto={error} />

      {cargando && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {vacio && (
        <section className="pagina__vacia">
          <p>Todavía no tienes envíos.</p>
          <Link className="boton boton--principal" to="/envios/nuevo">
            Crear envío
          </Link>
        </section>
      )}

      {envios !== null && !vacio && (
        <ul className="envios__lista">
          {envios.map((envio) => (
            <li key={envio.id}>
              <Link className="guia-enlace" to={`/envios/${envio.id}`}>
                <GuiaEnvio
                  id={envio.id}
                  estado={envio.estado}
                  tamano={envio.tamano}
                  distanciaKm={envio.distanciaKm}
                  costo={envio.costo}
                  descripcion={envio.descripcionPaquete}
                  minutosEstimados={envio.minutosEstimados}
                />
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
