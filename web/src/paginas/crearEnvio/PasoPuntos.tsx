import { useEffect, useRef, useState } from 'react'
import type { LugarEncontrado, TipoLugar } from '../../api/tipos'
import { BuscadorDireccion } from '../../componentes/BuscadorDireccion'
import { Boton } from '../../componentes/Boton'
import { MapaPuntos, type CualPunto, type FocoMapa } from '../../componentes/MapaPuntos'
import { Mensaje } from '../../componentes/Mensaje'
import { describirDetalleDireccion } from '../../utilidades/direccion'
import { distanciaKm, type Punto } from '../../utilidades/geo'
import { DatosPunto } from './DatosPunto'
import { DetallesDireccion } from './DetallesDireccion'
import {
  DISTANCIA_MINIMA_KM,
  validarDetallesDireccion,
  type FormularioEnvio,
} from './formulario'
import { useDireccionPunto } from './useDireccionPunto'

interface PropiedadesPasoPuntos {
  formulario: FormularioEnvio
  cambiar: (cambios: Partial<FormularioEnvio>) => void
}

type Etapa = 'recogida' | 'detalleRecogida' | 'entrega' | 'detalleEntrega' | 'resumen'

const SIN_UBICACION = 'Tu navegador no permite usar la ubicación. Toca el mapa para marcar el punto.'
const UBICACION_DENEGADA =
  'No pudimos acceder a tu ubicación. Permite el acceso en tu navegador o toca el mapa para marcar el punto.'
const UBICACION_FALLIDA = 'No pudimos obtener tu ubicación ahora. Toca el mapa para marcar el punto.'
const AYUDA_MAPA =
  'Pon el punto justo en la puerta y del lado correcto de la calle. Así el repartidor llega sin dar vueltas.'
const MISMO_LUGAR = 'La recogida y la entrega están en el mismo lugar. Revisa los puntos.'
const SIN_DIRECCION = 'Punto marcado en el mapa'

function ResumenPunto({ punto }: { punto: Punto | null }) {
  const { cargando, direccion } = useDireccionPunto(punto)

  return (
    <p className="punto__direccion" aria-live="polite">
      {!punto && 'Sin punto.'}
      {punto && cargando && 'Buscando dirección...'}
      {punto && !cargando && (direccion ?? SIN_DIRECCION)}
    </p>
  )
}

function detalleDe(
  tipo: TipoLugar | null,
  edificio: string,
  piso: string,
  apartamento: string,
  indicaciones: string,
): string {
  return describirDetalleDireccion({
    tipoLugar: tipo ?? 'Otro',
    edificio: edificio.trim() || null,
    piso: piso.trim() || null,
    apartamento: apartamento.trim() || null,
    indicaciones: indicaciones.trim() || null,
  })
}

export function PasoPuntos({ formulario, cambiar }: PropiedadesPasoPuntos) {
  const [ubicando, setUbicando] = useState(false)
  const [avisoUbicacion, setAvisoUbicacion] = useState<string | null>(null)
  const [errorDetalles, setErrorDetalles] = useState<string | null>(null)
  const [foco, setFoco] = useState<FocoMapa | null>(null)
  const instruccionRef = useRef<HTMLHeadingElement>(null)
  const etapaAnterior = useRef<Etapa | null>(null)

  const { origen, destino, recogidaConfirmada, recogidaDetallesConfirmados, entregaConfirmada, entregaDetallesConfirmados } =
    formulario
  const etapa: Etapa = !recogidaConfirmada
    ? 'recogida'
    : !recogidaDetallesConfirmados
      ? 'detalleRecogida'
      : !entregaConfirmada
        ? 'entrega'
        : !entregaDetallesConfirmados
          ? 'detalleEntrega'
          : 'resumen'
  const activo: CualPunto = etapa === 'entrega' ? 'destino' : 'origen'
  const puntosCerca = origen !== null && destino !== null && distanciaKm(origen, destino) < DISTANCIA_MINIMA_KM
  const enElMapa = etapa === 'recogida' || etapa === 'entrega'

  useEffect(() => {
    if (etapaAnterior.current === null) {
      etapaAnterior.current = etapa
      return
    }
    if (etapaAnterior.current === etapa) return
    etapaAnterior.current = etapa
    instruccionRef.current?.focus()
  }, [etapa])

  function actualizar(cambios: Partial<FormularioEnvio>) {
    setErrorDetalles(null)
    cambiar(cambios)
  }

  function colocar(cual: CualPunto, punto: Punto) {
    actualizar(cual === 'origen' ? { origen: punto } : { destino: punto })
    setFoco({ ...punto, clave: Date.now() })
  }

  function marcar(punto: Punto) {
    actualizar(activo === 'origen' ? { origen: punto } : { destino: punto })
  }

  function mover(cual: CualPunto, punto: Punto) {
    actualizar(cual === 'origen' ? { origen: punto } : { destino: punto })
  }

  function elegirLugar(lugar: LugarEncontrado) {
    colocar(activo, { lat: lugar.latitud, lng: lugar.longitud })
  }

  function usarMiUbicacion() {
    setAvisoUbicacion(null)

    if (!('geolocation' in navigator)) {
      setAvisoUbicacion(SIN_UBICACION)
      return
    }

    setUbicando(true)
    navigator.geolocation.getCurrentPosition(
      (posicion) => {
        colocar(activo, { lat: posicion.coords.latitude, lng: posicion.coords.longitude })
        setUbicando(false)
      },
      (error) => {
        setAvisoUbicacion(error.code === error.PERMISSION_DENIED ? UBICACION_DENEGADA : UBICACION_FALLIDA)
        setUbicando(false)
      },
      { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 },
    )
  }

  function confirmarRecogida() {
    if (!origen) return
    setAvisoUbicacion(null)
    actualizar({ recogidaConfirmada: true, recogidaDetallesConfirmados: false })
  }

  function confirmarDetallesRecogida() {
    const error = validarDetallesDireccion(formulario, 'recogida')
    if (error) {
      setErrorDetalles(error)
      return
    }
    setErrorDetalles(null)
    actualizar({ recogidaDetallesConfirmados: true })
  }

  function confirmarEntrega() {
    if (!destino) return
    setAvisoUbicacion(null)
    actualizar({ entregaConfirmada: true, entregaDetallesConfirmados: false })
  }

  function confirmarDetallesEntrega() {
    const error = validarDetallesDireccion(formulario, 'entrega')
    if (error) {
      setErrorDetalles(error)
      return
    }
    setErrorDetalles(null)
    actualizar({ entregaDetallesConfirmados: true })
  }

  function cambiarRecogida() {
    setAvisoUbicacion(null)
    actualizar({
      recogidaConfirmada: false,
      recogidaDetallesConfirmados: false,
      entregaConfirmada: false,
      entregaDetallesConfirmados: false,
    })
  }

  function cambiarEntrega() {
    setAvisoUbicacion(null)
    actualizar({ entregaConfirmada: false, entregaDetallesConfirmados: false })
  }

  const instruccion =
    etapa === 'recogida'
      ? 'Paso 1 de 2: marca dónde se recoge'
      : etapa === 'detalleRecogida'
        ? 'Detalles de la recogida'
        : etapa === 'entrega'
          ? 'Paso 2 de 2: marca dónde se entrega'
          : etapa === 'detalleEntrega'
            ? 'Detalles de la entrega'
            : 'Revisa tus puntos'

  const ayudaUbicacion =
    etapa === 'entrega' ? 'Tu ubicación se usará como punto de entrega.' : 'Tu ubicación se usará como punto de recogida.'

  return (
    <>
      <h3 className="puntos__instruccion" ref={instruccionRef} tabIndex={-1}>
        {instruccion}
      </h3>

      {enElMapa && (
        <>
          <BuscadorDireccion alElegir={elegirLugar} />

          <div className="puntos__acciones">
            <Boton cargando={ubicando} onClick={usarMiUbicacion}>
              Usar mi ubicación
            </Boton>
          </div>
          <p className="campo__ayuda">{ayudaUbicacion}</p>
          <Mensaje tipo="error" texto={avisoUbicacion} />
        </>
      )}

      <MapaPuntos
        origen={origen}
        destino={destino}
        alTocar={enElMapa ? marcar : undefined}
        alMover={mover}
        foco={foco}
        origenMovible={etapa === 'recogida'}
        destinoMovible={etapa === 'entrega'}
        mostrarRuta={etapa === 'resumen'}
      />

      {enElMapa && <p className="campo__ayuda">{AYUDA_MAPA}</p>}

      {etapa === 'recogida' && (
        <>
          <DatosPunto numero="1" nombre="Recogida" clase="recogida" punto={origen} />
          <Boton variante="principal" disabled={!origen} onClick={confirmarRecogida}>
            Confirmar recogida
          </Boton>
        </>
      )}

      {etapa === 'detalleRecogida' && (
        <>
          <DatosPunto numero="1" nombre="Recogida" clase="recogida" punto={origen}>
            <DetallesDireccion
              cual="recogida"
              tipo={formulario.origenTipoLugar}
              edificio={formulario.origenEdificio}
              piso={formulario.origenPiso}
              apartamento={formulario.origenApartamento}
              indicaciones={formulario.origenIndicaciones}
              referencia={formulario.origenReferencia}
              alCambiarTipo={(tipo) => actualizar({ origenTipoLugar: tipo })}
              alCambiarEdificio={(valor) => actualizar({ origenEdificio: valor })}
              alCambiarPiso={(valor) => actualizar({ origenPiso: valor })}
              alCambiarApartamento={(valor) => actualizar({ origenApartamento: valor })}
              alCambiarIndicaciones={(valor) => actualizar({ origenIndicaciones: valor })}
              alCambiarReferencia={(valor) => actualizar({ origenReferencia: valor })}
            />
          </DatosPunto>
          <Mensaje tipo="error" texto={errorDetalles} />
          <div className="puntos__acciones">
            <Boton variante="texto" onClick={cambiarRecogida}>
              Cambiar punto de recogida
            </Boton>
            <Boton variante="principal" onClick={confirmarDetallesRecogida}>
              Continuar a la entrega
            </Boton>
          </div>
        </>
      )}

      {etapa === 'entrega' && (
        <>
          <DatosPunto numero="2" nombre="Entrega" clase="entrega" punto={destino} />
          {puntosCerca && <Mensaje tipo="error" texto={MISMO_LUGAR} />}
          <Boton variante="principal" disabled={!destino} onClick={confirmarEntrega}>
            Confirmar entrega
          </Boton>
        </>
      )}

      {etapa === 'detalleEntrega' && (
        <>
          <DatosPunto numero="2" nombre="Entrega" clase="entrega" punto={destino}>
            <DetallesDireccion
              cual="entrega"
              tipo={formulario.destinoTipoLugar}
              edificio={formulario.destinoEdificio}
              piso={formulario.destinoPiso}
              apartamento={formulario.destinoApartamento}
              indicaciones={formulario.destinoIndicaciones}
              referencia={formulario.destinoReferencia}
              alCambiarTipo={(tipo) => actualizar({ destinoTipoLugar: tipo })}
              alCambiarEdificio={(valor) => actualizar({ destinoEdificio: valor })}
              alCambiarPiso={(valor) => actualizar({ destinoPiso: valor })}
              alCambiarApartamento={(valor) => actualizar({ destinoApartamento: valor })}
              alCambiarIndicaciones={(valor) => actualizar({ destinoIndicaciones: valor })}
              alCambiarReferencia={(valor) => actualizar({ destinoReferencia: valor })}
            />
          </DatosPunto>
          {puntosCerca && <Mensaje tipo="error" texto={MISMO_LUGAR} />}
          <Mensaje tipo="error" texto={errorDetalles} />
          <div className="puntos__acciones">
            <Boton variante="texto" onClick={cambiarEntrega}>
              Cambiar punto de entrega
            </Boton>
            <Boton variante="principal" onClick={confirmarDetallesEntrega}>
              Continuar al resumen
            </Boton>
          </div>
        </>
      )}

      {etapa === 'resumen' && (
        <div className="puntos__resumen">
          <section className="punto" aria-label="Recogida confirmada">
            <h3 className="punto__titulo">
              <span className="leyenda__punto leyenda__punto--recogida" aria-hidden="true">
                1
              </span>
              Recogida
            </h3>
            <ResumenPunto punto={origen} />
            <p className="punto__referencia">
              {detalleDe(
                formulario.origenTipoLugar,
                formulario.origenEdificio,
                formulario.origenPiso,
                formulario.origenApartamento,
                formulario.origenIndicaciones,
              )}
            </p>
            {formulario.origenReferencia.trim() && (
              <p className="punto__referencia">Referencia: {formulario.origenReferencia.trim()}</p>
            )}
            <Boton variante="texto" onClick={cambiarRecogida}>
              Cambiar recogida
            </Boton>
          </section>

          <section className="punto" aria-label="Entrega confirmada">
            <h3 className="punto__titulo">
              <span className="leyenda__punto leyenda__punto--entrega" aria-hidden="true">
                2
              </span>
              Entrega
            </h3>
            <ResumenPunto punto={destino} />
            <p className="punto__referencia">
              {detalleDe(
                formulario.destinoTipoLugar,
                formulario.destinoEdificio,
                formulario.destinoPiso,
                formulario.destinoApartamento,
                formulario.destinoIndicaciones,
              )}
            </p>
            {formulario.destinoReferencia.trim() && (
              <p className="punto__referencia">Referencia: {formulario.destinoReferencia.trim()}</p>
            )}
            <Boton variante="texto" onClick={cambiarEntrega}>
              Cambiar entrega
            </Boton>
          </section>

          {puntosCerca && <Mensaje tipo="error" texto={MISMO_LUGAR} />}
        </div>
      )}
    </>
  )
}
