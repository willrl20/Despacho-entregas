export type RolUsuario = 'Estandar' | 'Administrador'

export interface Usuario {
  id: number
  correo: string
  rol: RolUsuario
}

export interface RespuestaMensaje {
  mensaje: string
}

export interface RespuestaToken {
  token: string
}

export interface RespuestaSolicitud {
  id: number
  mensaje: string
}

export type EstadoEnvio = 'Pendiente' | 'Asignado' | 'EnRuta' | 'Entregado' | 'Cancelado'

export type TamanoPaquete = 'Pequeno' | 'Mediano' | 'Grande'

export interface Envio {
  id: number
  modalidad: string
  estado: EstadoEnvio
  descripcionPaquete: string
  tamano: TamanoPaquete
  distanciaKm: number
  costo: number
  repartidorId: number | null
  creadoEnUtc: string
  minutosEstimados: number
}

export interface EnvioCliente extends Envio {
  codigoRecogida: string | null
  codigoEntrega: string | null
}

export type ModalidadEnvio = 'Enviar' | 'Recibir'

export interface DatosEnvio {
  modalidad: ModalidadEnvio
  origenLatitud: number
  origenLongitud: number
  origenReferencia: string | null
  destinoLatitud: number
  destinoLongitud: number
  destinoReferencia: string | null
  contactoNombre: string
  contactoTelefono: string
  descripcionPaquete: string
  tamano: TamanoPaquete
}

export interface Cotizacion {
  distanciaKm: number
  costo: number
  minutosEstimados: number
}

export interface RespuestaEnvioCreado {
  id: number
  mensaje: string
}

export interface LugarEncontrado {
  direccion: string
  latitud: number
  longitud: number
}

export interface EnvioDisponible {
  id: number
  tamano: TamanoPaquete
  distanciaKm: number
  costo: number
  creadoEnUtc: string
  minutosEstimados: number
}

export interface RutaEnvio {
  id: number
  modalidad: string
  estado: EstadoEnvio
  origenLatitud: number
  origenLongitud: number
  origenReferencia: string | null
  destinoLatitud: number
  destinoLongitud: number
  destinoReferencia: string | null
  contactoNombre: string
  contactoTelefono: string
  descripcionPaquete: string
  tamano: TamanoPaquete
}

export interface DireccionesEnvio {
  direccionOrigen: string
  direccionDestino: string
}
