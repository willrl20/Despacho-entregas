import type { DatosEnvio, ModalidadEnvio, TamanoPaquete, TipoLugar } from '../../api/tipos'
import { distanciaKm, type Punto } from '../../utilidades/geo'

export interface FormularioEnvio {
  modalidad: ModalidadEnvio | null
  origen: Punto | null
  destino: Punto | null
  origenReferencia: string
  origenTipoLugar: TipoLugar | null
  origenEdificio: string
  origenPiso: string
  origenApartamento: string
  origenIndicaciones: string
  destinoReferencia: string
  destinoTipoLugar: TipoLugar | null
  destinoEdificio: string
  destinoPiso: string
  destinoApartamento: string
  destinoIndicaciones: string
  recogidaConfirmada: boolean
  recogidaDetallesConfirmados: boolean
  entregaConfirmada: boolean
  entregaDetallesConfirmados: boolean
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
  origenTipoLugar: null,
  origenEdificio: '',
  origenPiso: '',
  origenApartamento: '',
  origenIndicaciones: '',
  destinoReferencia: '',
  destinoTipoLugar: null,
  destinoEdificio: '',
  destinoPiso: '',
  destinoApartamento: '',
  destinoIndicaciones: '',
  recogidaConfirmada: false,
  recogidaDetallesConfirmados: false,
  entregaConfirmada: false,
  entregaDetallesConfirmados: false,
  descripcion: '',
  tamano: null,
  contactoNombre: '',
  contactoTelefono: '',
}

export const DISTANCIA_MINIMA_KM = 0.05
const PATRON_TELEFONO = /^[0-9+()\-\s]{7,20}$/

export function puntosListos(f: FormularioEnvio): boolean {
  if (!f.recogidaConfirmada || !f.recogidaDetallesConfirmados) return false
  if (!f.entregaConfirmada || !f.entregaDetallesConfirmados) return false
  if (!f.origen || !f.destino) return false
  return distanciaKm(f.origen, f.destino) >= DISTANCIA_MINIMA_KM
}

export function validarDetallesDireccion(f: FormularioEnvio, cual: 'recogida' | 'entrega'): string | null {
  const esRecogida = cual === 'recogida'
  const tipo = esRecogida ? f.origenTipoLugar : f.destinoTipoLugar
  const edificio = esRecogida ? f.origenEdificio : f.destinoEdificio
  const piso = esRecogida ? f.origenPiso : f.destinoPiso
  const apartamento = esRecogida ? f.origenApartamento : f.destinoApartamento
  const indicaciones = esRecogida ? f.origenIndicaciones : f.destinoIndicaciones
  const referencia = esRecogida ? f.origenReferencia : f.destinoReferencia
  const nombre = esRecogida ? 'la recogida' : 'la entrega'

  if (!tipo) return `Elige el tipo de lugar de ${nombre}.`
  if (tipo === 'Edificio') {
    if (edificio.trim() === '') return `Escribe el nombre del edificio de ${nombre}.`
    if (edificio.trim().length > 100) return 'El nombre del edificio no puede pasar de 100 caracteres.'
    if (piso.trim().length > 20) return 'El piso no puede pasar de 20 caracteres.'
    if (apartamento.trim().length > 20) return 'El apartamento no puede pasar de 20 caracteres.'
  }
  if (indicaciones.trim().length > 150) return 'La indicación no puede pasar de 150 caracteres.'
  if (referencia.trim().length > 200) return 'La referencia no puede pasar de 200 caracteres.'
  return null
}

export function validarPaso(paso: number, f: FormularioEnvio): string | null {
  if (paso === 1) {
    return f.modalidad ? null : 'Elige si quieres enviar o recibir un paquete.'
  }

  if (paso === 2) {
    if (!f.origen) return 'Marca en el mapa el punto de recogida.'
    if (!f.recogidaConfirmada) return 'Confirma el punto de recogida.'
    if (!f.recogidaDetallesConfirmados) {
      return validarDetallesDireccion(f, 'recogida') ?? 'Confirma los detalles de la recogida.'
    }
    if (!f.destino) return 'Marca en el mapa el punto de entrega.'
    if (!f.entregaConfirmada) return 'Confirma el punto de entrega.'
    if (!f.entregaDetallesConfirmados) {
      return validarDetallesDireccion(f, 'entrega') ?? 'Confirma los detalles de la entrega.'
    }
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
    origenTipoLugar: f.origenTipoLugar,
    origenEdificio: f.origenTipoLugar === 'Edificio' ? f.origenEdificio.trim() || null : null,
    origenPiso: f.origenTipoLugar === 'Edificio' ? f.origenPiso.trim() || null : null,
    origenApartamento: f.origenTipoLugar === 'Edificio' ? f.origenApartamento.trim() || null : null,
    origenIndicaciones: f.origenIndicaciones.trim() || null,
    destinoLatitud: f.destino.lat,
    destinoLongitud: f.destino.lng,
    destinoReferencia: f.destinoReferencia.trim() || null,
    destinoTipoLugar: f.destinoTipoLugar,
    destinoEdificio: f.destinoTipoLugar === 'Edificio' ? f.destinoEdificio.trim() || null : null,
    destinoPiso: f.destinoTipoLugar === 'Edificio' ? f.destinoPiso.trim() || null : null,
    destinoApartamento: f.destinoTipoLugar === 'Edificio' ? f.destinoApartamento.trim() || null : null,
    destinoIndicaciones: f.destinoIndicaciones.trim() || null,
    contactoNombre: f.contactoNombre.trim(),
    contactoTelefono: f.contactoTelefono.trim(),
    descripcionPaquete: f.descripcion.trim(),
    tamano: f.tamano,
  }
}
