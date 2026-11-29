import { useEffect, useMemo, useRef, useState } from 'react'
import { mensajeDeError } from '../../api/cliente'
import { verNavegacion } from '../../api/repartidor'
import type { EstadoEnvio, NavegacionEnvio } from '../../api/tipos'
import type { Punto } from '../../utilidades/geo'
import {
  avanceEnRuta,
  distanciaMetros,
  fraseAlGirar,
  fraseConDistancia,
  largoTrazado,
  siguienteIndicacion,
  type Indicacion,
} from '../../utilidades/navegacion'

const METROS_FUERA_DE_RUTA = 50
const METROS_LLEGADA = 30
const METROS_AVISO_CERCA = 250
const METROS_AVISO_AHORA = 60
const ESPERA_ENTRE_CALCULOS_MS = 20000
const CLAVE_VOZ = 'dashgo.voz'

export interface EstadoNavegacion {
  navegacion: NavegacionEnvio | null
  trazado: Punto[]
  indicacion: Indicacion | null
  metrosRestantes: number | null
  minutosRestantes: number | null
  fueraDeRuta: boolean
  llego: boolean
  calculando: boolean
  error: string | null
  vozActiva: boolean
  cambiarVoz: () => void
}

function leerPreferenciaVoz(): boolean {
  try {
    return localStorage.getItem(CLAVE_VOZ) !== 'no'
  } catch {
    return true
  }
}

function guardarPreferenciaVoz(activa: boolean) {
  try {
    localStorage.setItem(CLAVE_VOZ, activa ? 'si' : 'no')
  } catch {
    // Sin almacenamiento, la preferencia dura solo mientras la página está abierta.
  }
}

export function puedeHablar(): boolean {
  return typeof window !== 'undefined' && 'speechSynthesis' in window
}

export function hablar(texto: string) {
  if (!puedeHablar()) return
  const sintesis = window.speechSynthesis
  const frase = new SpeechSynthesisUtterance(texto)
  frase.lang = 'es-ES'
  const voz = sintesis.getVoices().find((v) => v.lang.toLowerCase().startsWith('es'))
  if (voz) frase.voice = voz
  frase.rate = 1
  sintesis.cancel()
  sintesis.speak(frase)
}

export function nombreLugar(navegacion: NavegacionEnvio | null, estado: EstadoEnvio): string {
  const destino = navegacion?.destino ?? (estado === 'Asignado' ? 'Recogida' : 'Entrega')
  return destino === 'Recogida' ? 'la recogida' : 'la entrega'
}

export function useNavegacion(idEnvio: number, estadoEnvio: EstadoEnvio, posicion: Punto | null, activa: boolean): EstadoNavegacion {
  const [navegacion, setNavegacion] = useState<NavegacionEnvio | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [vozActiva, setVozActiva] = useState(leerPreferenciaVoz)
  const enCurso = useRef(false)
  const ultimoCalculo = useRef(0)
  const avisados = useRef(new Set<string>())

  const trazado = useMemo<Punto[]>(
    () => navegacion?.ruta.trazado.map((p) => ({ lat: p.latitud, lng: p.longitud })) ?? [],
    [navegacion],
  )

  const vigente = navegacion !== null && navegacion.estado === estadoEnvio
  const avance = vigente && posicion ? avanceEnRuta(posicion, trazado) : null
  const fueraDeRuta = avance !== null && avance.separacion > METROS_FUERA_DE_RUTA
  const indicacion = vigente && avance ? siguienteIndicacion(navegacion.ruta, avance.recorrido) : null

  const largoTotal = useMemo(() => largoTrazado(trazado), [trazado])
  const largo = trazado.length > 1 && avance ? Math.max(0, largoTotal - avance.recorrido) : null
  const destino = navegacion ? { lat: navegacion.puntoDestino.latitud, lng: navegacion.puntoDestino.longitud } : null
  const llego = vigente && posicion !== null && destino !== null && distanciaMetros(posicion, destino) <= METROS_LLEGADA
  const metrosRestantes = llego ? 0 : largo
  const minutosRestantes =
    vigente && metrosRestantes !== null && navegacion.ruta.distanciaMetros > 0
      ? Math.max(1, Math.ceil((navegacion.ruta.duracionSegundos * (metrosRestantes / navegacion.ruta.distanciaMetros)) / 60))
      : null

  // Pide la ruta al empezar, cuando cambia el destino (recogida → entrega) y cuando el repartidor se sale de ella.
  useEffect(() => {
    if (!activa || !posicion || enCurso.current) return
    const necesitaRuta = !vigente
    if (!necesitaRuta && !fueraDeRuta) return
    const espera = necesitaRuta && error === null ? 0 : ESPERA_ENTRE_CALCULOS_MS
    if (Date.now() - ultimoCalculo.current < espera) return

    enCurso.current = true
    ultimoCalculo.current = Date.now()
    if (fueraDeRuta && vozActiva) hablar('Recalculando la ruta')

    verNavegacion(idEnvio, posicion.lat, posicion.lng)
      .then((nueva) => {
        avisados.current.clear()
        setNavegacion(nueva)
        setError(null)
      })
      .catch((fallo: unknown) => setError(mensajeDeError(fallo)))
      .finally(() => {
        enCurso.current = false
      })
  }, [activa, posicion, vigente, fueraDeRuta, error, idEnvio, vozActiva])

  // Indicaciones habladas: una vez al aparecer el giro, otra a unos 200 m y otra justo al llegar a él.
  useEffect(() => {
    if (!activa || !vozActiva || !vigente || fueraDeRuta) return
    const lugar = nombreLugar(navegacion, estadoEnvio)
    const clave = (nivel: string) => `${navegacion.estado}-${indicacion?.indice ?? 'fin'}-${nivel}`

    if (llego) {
      if (!avisados.current.has(clave('llegada'))) {
        avisados.current.add(clave('llegada'))
        hablar(`Llegaste a ${lugar}`)
      }
      return
    }
    if (!indicacion) return

    const metros = indicacion.metrosHastaGiro
    let nivel: string
    let frase: string
    if (metros <= METROS_AVISO_AHORA) {
      nivel = 'ahora'
      frase = fraseAlGirar(indicacion.paso, lugar)
    } else if (metros <= METROS_AVISO_CERCA) {
      nivel = 'cerca'
      frase = fraseConDistancia(indicacion.paso, metros, lugar)
    } else {
      nivel = 'lejos'
      frase = fraseConDistancia(indicacion.paso, metros, lugar)
    }

    if (avisados.current.has(clave(nivel))) return
    avisados.current.add(clave(nivel))
    hablar(frase)
  }, [activa, vozActiva, vigente, fueraDeRuta, llego, indicacion, navegacion, estadoEnvio])

  useEffect(() => {
    if (!activa) return
    return () => {
      if (puedeHablar()) window.speechSynthesis.cancel()
    }
  }, [activa])

  function cambiarVoz() {
    const nueva = !vozActiva
    setVozActiva(nueva)
    guardarPreferenciaVoz(nueva)
    if (nueva) hablar('Voz activada')
    else if (puedeHablar()) window.speechSynthesis.cancel()
  }

  return {
    navegacion: vigente ? navegacion : null,
    trazado: vigente ? trazado : [],
    indicacion,
    metrosRestantes,
    minutosRestantes,
    fueraDeRuta,
    llego,
    calculando: activa && !vigente && error === null,
    error,
    vozActiva,
    cambiarVoz,
  }
}
