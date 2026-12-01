export const ESTRELLAS = [1, 2, 3, 4, 5] as const

export function formatearPromedio(promedio: number): string {
  return promedio.toLocaleString('es-DO', { minimumFractionDigits: 1, maximumFractionDigits: 1 })
}

export function textoEstrellas(estrellas: number): string {
  return estrellas === 1 ? '1 estrella' : `${estrellas} estrellas`
}

export function textoCantidad(cantidad: number): string {
  return cantidad === 1 ? '1 calificación' : `${cantidad} calificaciones`
}
