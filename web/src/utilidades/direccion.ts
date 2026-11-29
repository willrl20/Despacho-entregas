import type { TipoLugar } from '../api/tipos'

export interface DetalleDireccion {
  tipoLugar: TipoLugar
  edificio: string | null
  piso: string | null
  apartamento: string | null
  indicaciones: string | null
}

export function nombreTipoLugar(tipo: TipoLugar): string {
  switch (tipo) {
    case 'Casa':
      return 'Casa'
    case 'Edificio':
      return 'Edificio'
    case 'Negocio':
      return 'Negocio'
    default:
      return 'Otro'
  }
}

export function describirDetalleDireccion(detalle: DetalleDireccion): string {
  const partes: string[] = []

  if (detalle.tipoLugar === 'Edificio') {
    partes.push(detalle.edificio ? `Edificio ${detalle.edificio}` : 'Edificio')
    if (detalle.piso) partes.push(`piso ${detalle.piso}`)
    if (detalle.apartamento) partes.push(`apto ${detalle.apartamento}`)
  } else {
    partes.push(nombreTipoLugar(detalle.tipoLugar))
  }

  let texto = partes.join(', ')
  if (detalle.indicaciones) texto += `. ${detalle.indicaciones}`
  return texto
}
