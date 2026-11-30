import type { PasoNavegacion, RutaNavegacion } from '../api/tipos'
import { distanciaKm, type Punto } from './geo'

const METROS_POR_GRADO = 111320
export const TIPO_LLEGADA = 10

export interface Avance {
  /** Metros recorridos sobre la ruta hasta el punto más cercano a la posición. */
  recorrido: number
  /** Metros que separan la posición de la ruta. */
  separacion: number
}

export interface Indicacion {
  indice: number
  paso: PasoNavegacion
  metrosHastaGiro: number
}

export function distanciaMetros(a: Punto, b: Punto): number {
  return distanciaKm(a, b) * 1000
}

// Proyecta la posición sobre cada tramo de la ruta (en un plano local, suficiente para unos pocos km)
// y se queda con el tramo más cercano.
export function avanceEnRuta(posicion: Punto, trazado: Punto[]): Avance {
  if (trazado.length === 0) return { recorrido: 0, separacion: Infinity }
  if (trazado.length === 1) return { recorrido: 0, separacion: distanciaMetros(posicion, trazado[0]) }

  const escalaLng = Math.cos((posicion.lat * Math.PI) / 180)
  const aPlano = (p: Punto) => ({
    x: (p.lng - posicion.lng) * METROS_POR_GRADO * escalaLng,
    y: (p.lat - posicion.lat) * METROS_POR_GRADO,
  })

  let mejor: Avance = { recorrido: 0, separacion: Infinity }
  let acumulado = 0

  for (let i = 0; i < trazado.length - 1; i++) {
    const a = aPlano(trazado[i])
    const b = aPlano(trazado[i + 1])
    const dx = b.x - a.x
    const dy = b.y - a.y
    const largo2 = dx * dx + dy * dy
    const largo = Math.sqrt(largo2)
    const t = largo2 === 0 ? 0 : Math.min(1, Math.max(0, -(a.x * dx + a.y * dy) / largo2))
    const px = a.x + t * dx
    const py = a.y + t * dy
    const separacion = Math.sqrt(px * px + py * py)

    if (separacion < mejor.separacion) mejor = { recorrido: acumulado + t * largo, separacion }
    acumulado += largo
  }

  return mejor
}

export function largoTrazado(trazado: Punto[]): number {
  let total = 0
  for (let i = 0; i < trazado.length - 1; i++) total += distanciaMetros(trazado[i], trazado[i + 1])
  return total
}

// El paso i empieza donde terminan los anteriores. El siguiente giro es el primer paso que
// empieza más adelante de donde va el repartidor.
export function siguienteIndicacion(ruta: RutaNavegacion, recorrido: number): Indicacion | null {
  const { pasos } = ruta
  if (pasos.length === 0) return null

  const escala = ruta.distanciaMetros > 0 ? largoTrazadoRuta(ruta) / ruta.distanciaMetros : 1
  let inicio = 0

  for (let i = 0; i < pasos.length; i++) {
    const inicioEnTrazado = inicio * escala
    if (i > 0 && inicioEnTrazado > recorrido + 5) {
      return { indice: i, paso: pasos[i], metrosHastaGiro: inicioEnTrazado - recorrido }
    }
    inicio += pasos[i].distanciaMetros
  }

  const ultimo = pasos.length - 1
  return { indice: ultimo, paso: pasos[ultimo], metrosHastaGiro: 0 }
}

const largos = new WeakMap<RutaNavegacion, number>()

function largoTrazadoRuta(ruta: RutaNavegacion): number {
  let largo = largos.get(ruta)
  if (largo === undefined) {
    largo = largoTrazado(ruta.trazado.map((p) => ({ lat: p.latitud, lng: p.longitud })))
    largos.set(ruta, largo)
  }
  return largo
}

export function redondearMetros(metros: number): number {
  if (metros < 100) return Math.max(10, Math.round(metros / 10) * 10)
  if (metros < 1000) return Math.round(metros / 50) * 50
  return Math.round(metros / 100) * 100
}

export function textoDistancia(metros: number): string {
  const redondo = redondearMetros(metros)
  if (redondo < 1000) return `${redondo} m`
  return `${new Intl.NumberFormat('es-DO', { maximumFractionDigits: 1 }).format(redondo / 1000)} km`
}

export function distanciaHablada(metros: number): string {
  const redondo = redondearMetros(metros)
  if (redondo < 1000) return `${redondo} metros`
  const km = new Intl.NumberFormat('es-DO', { maximumFractionDigits: 1 }).format(redondo / 1000)
  return redondo === 1000 ? '1 kilómetro' : `${km} kilómetros`
}

function enMinuscula(texto: string): string {
  return texto.charAt(0).toLowerCase() + texto.slice(1)
}

export function fraseConDistancia(paso: PasoNavegacion, metros: number, lugar: string): string {
  if (paso.tipo === TIPO_LLEGADA) return `En ${distanciaHablada(metros)} llegas a ${lugar}`
  return `En ${distanciaHablada(metros)}, ${enMinuscula(paso.instruccion)}`
}

export function fraseAlGirar(paso: PasoNavegacion, lugar: string): string {
  if (paso.tipo === TIPO_LLEGADA) return `Llegando a ${lugar}`
  return paso.instruccion
}

export type Flecha = 'recta' | 'izquierda' | 'derecha' | 'leve-izquierda' | 'leve-derecha' | 'cerrada-izquierda' | 'cerrada-derecha' | 'vuelta' | 'rotonda' | 'llegada'

// Tipos de maniobra de OpenRouteService.
export function flechaDe(tipo: number): Flecha {
  switch (tipo) {
    case 0:
      return 'izquierda'
    case 1:
      return 'derecha'
    case 2:
      return 'cerrada-izquierda'
    case 3:
      return 'cerrada-derecha'
    case 4:
    case 12:
      return 'leve-izquierda'
    case 5:
    case 13:
      return 'leve-derecha'
    case 7:
    case 8:
      return 'rotonda'
    case 9:
      return 'vuelta'
    case 10:
      return 'llegada'
    default:
      return 'recta'
  }
}
