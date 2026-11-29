import type { DatosEnvio, ModalidadEnvio, TamanoPaquete } from '../../api/tipos'
import { distanciaKm, type Punto } from '../../utilidades/geo'

export interface FormularioEnvio {
  modalidad: ModalidadEnvio | null
  origen: Punto | null
  destino: Punto | null
  origenReferencia: string
  destinoReferencia: string
  recogidaConfirmada: boolean
  entregaConfirmada: boolean
  descripcion: string
  tamano: TamanoPaquete | null
  contactoNombre: string
  contactoTelefono: string
}

export const FORMULARIO_INICIAL: FormularioEnvio = {
  modalidad: null,
  origen: null,
  destino: null,
  origenReferencia: '',
  destinoReferencia: '',
  recogidaConfirmada: false,
  entregaConfirmada: false,
  descripcion: '',
  tamano: null,
  contactoNombre: '',
  contactoTelefono: '',
}

export const DISTANCIA_MINIMA_KM = 0.05
const PATRON_TELEFONO = /^[0-9+()\-\s]{7,20}$/

export function puntosListos(f: FormularioEnvio): boolean {
  if (!f.recogidaConfirmada || !f.entregaConfirmada || !f.origen || !f.destino) return false
  return distanciaKm(f.origen, f.destino) >= DISTANCIA_MINIMA_KM
}

export function validarPaso(paso: number, f: FormularioEnvio): string | null {
  if (paso === 1) {
    return f.modalidad ? null : 'Elige si quieres enviar o recibir un paquete.'
  }

  if (paso === 2) {
    if (!f.origen) return 'Marca en el mapa el punto de recogida.'
    if (!f.recogidaConfirmada) return 'Confirma el punto de recogida.'
    if (!f.destino) return 'Marca en el mapa el punto de entrega.'
    if (!f.entregaConfirmada) return 'Confirma el punto de entrega.'
    if (distanciaKm(f.origen, f.destino) < DISTANCIA_MINIMA_KM) {
      return 'La recogida y la entrega están en el mismo lugar. Revisa los puntos.'
    }
    return null
  }

  if (paso === 3) {
    const descripcion = f.descripcion.trim()
    if (descripcion === '') return 'Describe el paquete, por ejemplo: Documentos.'
    if (descripcion.length > 200) return 'La descripción no puede pasar de 200 caracteres.'
    if (!f.tamano) return 'Elige el tamaño del paquete.'
    const nombre = f.contactoNombre.trim()
    if (nombre === '') return 'Escribe el nombre de la persona de contacto.'
    if (nombre.length > 100) return 'El nombre no puede pasar de 100 caracteres.'
    const telefono = f.contactoTelefono.trim()
    if (telefono === '') return 'Escribe un teléfono de contacto, por ejemplo 809-555-1234.'
    if (!PATRON_TELEFONO.test(telefono) || telefono.replace(/\D/g, '').length < 7) {
      return 'Escribe un teléfono válido, por ejemplo 809-555-1234.'
    }
  }

  return null
}

export function aDatosEnvio(f: FormularioEnvio): DatosEnvio | null {
  if (!f.modalidad || !f.origen || !f.destino || !f.tamano) return null

  return {
    modalidad: f.modalidad,
    origenLatitud: f.origen.lat,
    origenLongitud: f.origen.lng,
    origenReferencia: f.origenReferencia.trim() || null,
    destinoLatitud: f.destino.lat,
    destinoLongitud: f.destino.lng,
    destinoReferencia: f.destinoReferencia.trim() || null,
    contactoNombre: f.contactoNombre.trim(),
    contactoTelefono: f.contactoTelefono.trim(),
    descripcionPaquete: f.descripcion.trim(),
    tamano: f.tamano,
  }
}
