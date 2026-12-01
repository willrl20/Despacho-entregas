import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { mensajeDeError } from '../../api/cliente'
import { listarMisEntregas } from '../../api/repartidor'
import type { Envio } from '../../api/tipos'
import { GuiaEnvio } from '../../componentes/GuiaEnvio'
import { Mensaje } from '../../componentes/Mensaje'
import { MisCalificaciones } from '../../componentes/MisCalificaciones'
import { useActualizacionAutomatica } from '../../componentes/useActualizacionAutomatica'
import { mismosDatos } from '../../utilidades/comparar'

function ListaEntregas({ envios }: { envios: Envio[] }) {
  return (
    <ul className="envios__lista">
      {envios.map((envio) => (
        <li key={envio.id}>
          <Link className="guia-enlace" to={`/repartir/entregas/${envio.id}`}>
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
  )
}

export function MisEntregas() {
  const [envios, setEnvios] = useState<Envio[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let activo = true
    listarMisEntregas()
      .then((lista) => {
        if (activo) setEnvios(lista)
      })
      .catch((fallo: unknown) => {
        if (activo) setError(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [])

  const refrescar = useCallback(async () => {
    const lista = await listarMisEntregas()
    setEnvios((previo) => (mismosDatos(previo, lista) ? previo : lista))
    setError(null)
  }, [])

  useActualizacionAutomatica(refrescar)

  const enCurso = (envios ?? []).filter((e) => e.estado === 'Asignado' || e.estado === 'EnRuta')
  const terminadas = (envios ?? []).filter((e) => e.estado === 'Entregado' || e.estado === 'Cancelado')
  const cargando = envios === null && error === null

  return (
    <>
      <Mensaje tipo="error" texto={error} />

      <MisCalificaciones />

      {cargando && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {envios !== null && envios.length === 0 && (
        <section className="pagina__vacia">
          <p>Todavía no has aceptado envíos.</p>
          <Link className="boton boton--secundario" to="/repartir">
            Ver envíos disponibles
          </Link>
        </section>
      )}

      {enCurso.length > 0 && (
        <section className="entregas__grupo" aria-labelledby="titulo-en-curso">
          <h2 id="titulo-en-curso">En curso</h2>
          <ListaEntregas envios={enCurso} />
        </section>
      )}

      {terminadas.length > 0 && (
        <section className="entregas__grupo" aria-labelledby="titulo-terminadas">
          <h2 id="titulo-terminadas">Terminadas</h2>
          <ListaEntregas envios={terminadas} />
        </section>
      )}
    </>
  )
}
