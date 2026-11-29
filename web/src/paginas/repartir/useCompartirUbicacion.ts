import { useEffect, useRef, useState } from 'react'
import { actualizarUbicacion } from '../../api/repartidor'
import type { Punto } from '../../utilidades/geo'

export type EstadoUbicacion = 'apagado' | 'sin-soporte' | 'inseguro' | 'pidiendo' | 'compartiendo' | 'denegado' | 'error'

export interface UbicacionCompartida {
  estado: EstadoUbicacion
  posicion: Punto | null
  fallaEnvio: boolean
  pantallaEncendida: boolean
}

const INTERVALO_ENVIO_MS = 15000

function estadoInicial(activo: boolean): EstadoUbicacion {
  if (!activo) return 'apagado'
  if (!window.isSecureContext) return 'inseguro'
  if (!('geolocation' in navigator)) return 'sin-soporte'
  return 'pidiendo'
}

export function useCompartirUbicacion(idEnvio: number, activo: boolean): UbicacionCompartida {
  const [lectura, setLectura] = useState<'compartiendo' | 'denegado' | 'error' | null>(null)
  const [posicion, setPosicion] = useState<Punto | null>(null)
  const [fallaEnvio, setFallaEnvio] = useState(false)
  const [pantallaEncendida, setPantallaEncendida] = useState(false)
  const ultimaPosicion = useRef<Punto | null>(null)
  const ultimoEnvio = useRef(0)
  const enviando = useRef(false)

  useEffect(() => {
    if (estadoInicial(activo) !== 'pidiendo') return

    let vigente = true

    async function enviar() {
      const punto = ultimaPosicion.current
      if (!vigente || !punto || enviando.current) return
      enviando.current = true
      ultimoEnvio.current = Date.now()
      try {
        await actualizarUbicacion(idEnvio, punto.lat, punto.lng)
        if (vigente) setFallaEnvio(false)
      } catch {
        if (vigente) setFallaEnvio(true)
      } finally {
        enviando.current = false
      }
    }

    const vigilancia = navigator.geolocation.watchPosition(
      (lectura) => {
        if (!vigente) return
        const punto = { lat: lectura.coords.latitude, lng: lectura.coords.longitude }
        const primera = ultimaPosicion.current === null
        ultimaPosicion.current = punto
        setPosicion(punto)
        setLectura('compartiendo')
        if (primera || Date.now() - ultimoEnvio.current >= INTERVALO_ENVIO_MS) void enviar()
      },
      (fallo) => {
        if (!vigente) return
        setLectura(fallo.code === fallo.PERMISSION_DENIED ? 'denegado' : 'error')
      },
      { enableHighAccuracy: true, maximumAge: 5000, timeout: 30000 },
    )

    // Aunque el repartidor esté parado, el cliente debe saber que la ubicación sigue al día.
    const temporizador = window.setInterval(() => {
      if (Date.now() - ultimoEnvio.current >= INTERVALO_ENVIO_MS) void enviar()
    }, INTERVALO_ENVIO_MS)

    return () => {
      vigente = false
      navigator.geolocation.clearWatch(vigilancia)
      window.clearInterval(temporizador)
      ultimaPosicion.current = null
      ultimoEnvio.current = 0
      setLectura(null)
      setPosicion(null)
      setFallaEnvio(false)
    }
  }, [idEnvio, activo])

  // Mantiene la pantalla encendida: si el teléfono se bloquea, el navegador deja de dar la ubicación.
  useEffect(() => {
    if (!activo || !('wakeLock' in navigator)) return

    let vigente = true
    let bloqueo: WakeLockSentinel | null = null

    async function pedir() {
      if (!vigente || document.visibilityState !== 'visible' || (bloqueo && !bloqueo.released)) return
      try {
        bloqueo = await navigator.wakeLock.request('screen')
        if (!vigente) {
          void bloqueo.release()
          return
        }
        setPantallaEncendida(true)
        bloqueo.addEventListener('release', () => {
          if (vigente) setPantallaEncendida(false)
        })
      } catch {
        if (vigente) setPantallaEncendida(false)
      }
    }

    function alCambiarVisibilidad() {
      if (document.visibilityState === 'visible') void pedir()
    }

    void pedir()
    document.addEventListener('visibilitychange', alCambiarVisibilidad)

    return () => {
      vigente = false
      document.removeEventListener('visibilitychange', alCambiarVisibilidad)
      if (bloqueo && !bloqueo.released) void bloqueo.release()
      setPantallaEncendida(false)
    }
  }, [activo])

  const base = estadoInicial(activo)
  const estado: EstadoUbicacion = base === 'pidiendo' ? (lectura ?? 'pidiendo') : base

  return { estado, posicion: base === 'pidiendo' ? posicion : null, fallaEnvio, pantallaEncendida }
}
