import type { Documento } from '../api/tipos'

export interface Requisito {
  nombre: string
  ayuda: string
  acepta: string
}

// El nombre del requisito va al principio del archivo, así el administrador sabe qué es cada uno.
export const REQUISITOS: Requisito[] = [
  { nombre: 'Foto de perfil', ayuda: 'Una foto tuya de frente, con la cara bien visible.', acepta: 'image/*' },
  { nombre: 'Cédula', ayuda: 'Foto o PDF de tu cédula, por los dos lados.', acepta: 'image/*,application/pdf' },
  { nombre: 'Licencia de conducir', ayuda: 'Foto o PDF de tu licencia vigente.', acepta: 'image/*,application/pdf' },
  { nombre: 'Matrícula del vehículo', ayuda: 'Foto o PDF de la matrícula del vehículo que vas a usar.', acepta: 'image/*,application/pdf' },
]

export const PREFIJO_VEHICULO = 'Vehículo - '
export const TAMANO_MAXIMO = 10 * 1024 * 1024

export function documentoDe(documentos: Documento[], nombre: string): Documento | undefined {
  return documentos.find((documento) => documento.nombre.startsWith(`${nombre} - `))
}

