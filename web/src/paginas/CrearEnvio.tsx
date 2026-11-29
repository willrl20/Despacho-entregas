import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { mensajeDeError } from '../api/cliente'
import { cotizarEnvio, crearEnvio } from '../api/envios'
import type { Cotizacion, MetodoPago } from '../api/tipos'
import { Boton } from '../componentes/Boton'
import { IndicadorPasos } from '../componentes/IndicadorPasos'
import { LanzamientoCaja } from '../componentes/LanzamientoCaja'
import { Mensaje } from '../componentes/Mensaje'
import '../estilos/crear-envio.css'
import {
  aDatosEnvio,
  FORMULARIO_INICIAL,
  puntosListos,
  validarPaso,
  type FormularioEnvio,
} from './crearEnvio/formulario'
import { PasoConfirmar } from './crearEnvio/PasoConfirmar'
import { PasoModalidad } from './crearEnvio/PasoModalidad'
import { PasoPaquete } from './crearEnvio/PasoPaquete'
import { PasoPuntos } from './crearEnvio/PasoPuntos'

const NOMBRES_PASOS = ['Tipo de envío', 'Puntos', 'Paquete', 'Confirmar']
const TITULOS_PASOS = ['¿Enviar o recibir?', 'Puntos en el mapa', 'El paquete', 'Precio y confirmar']
const ULTIMO_PASO = 4

export function CrearEnvio() {
  const navigate = useNavigate()
  const [paso, setPaso] = useState(1)
  const [formulario, setFormulario] = useState<FormularioEnvio>(FORMULARIO_INICIAL)
  const [errorValidacion, setErrorValidacion] = useState<string | null>(null)
  const [cotizacion, setCotizacion] = useState<Cotizacion | null>(null)
  const [errorApi, setErrorApi] = useState<string | null>(null)
  const [creando, setCreando] = useState(false)
  const [creadoId, setCreadoId] = useState<number | null>(null)
  const [metodoPago, setMetodoPago] = useState<MetodoPago | null>(null)
  const titulo = useRef<HTMLHeadingElement>(null)
  const pasoAnterior = useRef(paso)

  useEffect(() => {
    if (pasoAnterior.current !== paso) {
      pasoAnterior.current = paso
      titulo.current?.focus()
    }
  }, [paso])

  useEffect(() => {
    if (paso !== ULTIMO_PASO) return
    const datos = aDatosEnvio(formulario)
    if (!datos) return

    let activo = true
    cotizarEnvio(datos)
      .then((resultado) => {
        if (activo) setCotizacion(resultado)
      })
      .catch((fallo: unknown) => {
        if (activo) setErrorApi(mensajeDeError(fallo))
      })

    return () => {
      activo = false
    }
  }, [paso, formulario])

  function cambiar(cambios: Partial<FormularioEnvio>) {
    setErrorValidacion(null)
    setFormulario((actual) => ({ ...actual, ...cambios }))
  }

  function irAPaso(nuevo: number) {
    setErrorValidacion(null)
    setErrorApi(null)
    setCotizacion(null)
    setPaso(nuevo)
  }

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()

    if (paso < ULTIMO_PASO) {
      const mensaje = validarPaso(paso, formulario)
      if (mensaje) {
        setErrorValidacion(mensaje)
        return
      }
      irAPaso(paso + 1)
      return
    }

    const datos = aDatosEnvio(formulario)
    if (!datos || !cotizacion) return
    if (!metodoPago) {
      setErrorValidacion('Elige cómo vas a pagar: efectivo o tarjeta.')
      return
    }

    setErrorApi(null)
    setCreando(true)
    try {
      const respuesta = await crearEnvio({ ...datos, metodoPago })
      if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        navigate(`/envios/${respuesta.id}`, { replace: true })
      } else {
        setCreadoId(respuesta.id)
      }
    } catch (fallo) {
      setErrorApi(mensajeDeError(fallo))
    } finally {
      setCreando(false)
    }
  }

  const calculando = paso === ULTIMO_PASO && cotizacion === null && errorApi === null
  const listoPuntos = puntosListos(formulario)

  return (
    <>
      <h1>Crear envío</h1>

      <form className="asistente" noValidate onSubmit={enviar}>
        <IndicadorPasos nombres={NOMBRES_PASOS} actual={paso} />

        <section className="tarjeta asistente__paso" aria-labelledby="titulo-paso">
          <h2 id="titulo-paso" ref={titulo} tabIndex={-1}>
            {TITULOS_PASOS[paso - 1]}
          </h2>

          {paso === 1 && (
            <PasoModalidad valor={formulario.modalidad} alElegir={(modalidad) => cambiar({ modalidad })} />
          )}
          {paso === 2 && <PasoPuntos formulario={formulario} cambiar={cambiar} />}
          {paso === 3 && <PasoPaquete formulario={formulario} cambiar={cambiar} />}
          {paso === ULTIMO_PASO && (
            <PasoConfirmar
              formulario={formulario}
              cotizacion={cotizacion}
              calculando={calculando}
              metodoPago={metodoPago}
              alElegirPago={(metodo) => {
                setErrorValidacion(null)
                setMetodoPago(metodo)
              }}
            />
          )}

          <Mensaje tipo="error" texto={errorValidacion ?? errorApi} />
        </section>

        <div className="asistente__acciones">
          {paso === 1 ? (
            <Link className="boton boton--secundario" to="/">
              Atrás
            </Link>
          ) : (
            <Boton disabled={creando} onClick={() => irAPaso(paso - 1)}>
              Atrás
            </Boton>
          )}
          {paso < ULTIMO_PASO ? (
            <Boton
              type="submit"
              variante={paso === 2 && !listoPuntos ? 'secundario' : 'principal'}
              disabled={paso === 2 && !listoPuntos}
            >
              Siguiente
            </Boton>
          ) : (
            <Boton type="submit" variante="principal" cargando={creando} disabled={cotizacion === null}>
              Crear envío
            </Boton>
          )}
        </div>
      </form>

      {creadoId !== null && (
        <LanzamientoCaja alTerminar={() => navigate(`/envios/${creadoId}`, { replace: true })} />
      )}
    </>
  )
}
