import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { mensajeDeError } from '../../api/cliente'
import { aceptarEnvio, listarEnviosDisponibles } from '../../api/repartidor'
import type { EnvioDisponible } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { DialogoConfirmar } from '../../componentes/DialogoConfirmar'
import { GuiaEnvio } from '../../componentes/GuiaEnvio'
import { Mensaje } from '../../componentes/Mensaje'
import { numeroGuia } from '../../utilidades/formato'

export function Disponibles() {
  const navigate = useNavigate()
  const [envios, setEnvios] = useState<EnvioDisponible[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(true)
  const [recarga, setRecarga] = useState(0)
  const [porAceptar, setPorAceptar] = useState<number | null>(null)
  const [aceptando, setAceptando] = useState(false)

  useEffect(() => {
    let activo = true
    listarEnviosDisponibles()
      .then((lista) => {
        if (activo) {
          setEnvios(lista)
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

      {vacio && (
        <section className="pagina__vacia">
          <p>No hay envíos disponibles ahora. Vuelve a mirar en un rato.</p>
        </section>
      )}

      {envios !== null && !vacio && (
        <ul className="envios__lista">
          {envios.map((envio) => (
            <li key={envio.id} className="disponible">
              <GuiaEnvio
                id={envio.id}
                estado="Pendiente"
                tamano={envio.tamano}
                distanciaKm={envio.distanciaKm}
                costo={envio.costo}
              />
              <Boton
                variante="principal"
                aria-label={`Aceptar envío ${numeroGuia(envio.id)}`}
                onClick={() => setPorAceptar(envio.id)}
              >
                Aceptar envío
              </Boton>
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
