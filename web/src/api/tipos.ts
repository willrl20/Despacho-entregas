export type RolUsuario = 'Estandar' | 'Administrador'

export interface Usuario {
  id: number
  correo: string
  nombre: string | null
  rol: RolUsuario
}

export interface RepartidorDelEnvio {
  nombre: string | null
  vehiculo: string | null
  promedio: number | null
  calificaciones: number
}

export interface PasoHistorial {
  estadoAnterior: EstadoEnvio | null
  estadoNuevo: EstadoEnvio
  fechaUtc: string
}

export interface HistorialDelEnvio {
  envioId: number
  pasos: PasoHistorial[]
  pago: { metodo: MetodoPago; monto: number; cobradoEnUtc: string } | null
}

export interface CalificacionRecibida {
  envioId: number
  estrellas: number
  comentario: string | null
  calificadoEnUtc: string
}

export interface ResumenCalificaciones {
  promedio: number | null
  cantidad: number
  recientes: CalificacionRecibida[]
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

export type TipoLugar = 'Casa' | 'Edificio' | 'Negocio' | 'Otro'

export type MetodoPago = 'Efectivo' | 'Tarjeta'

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
  metodoPago: MetodoPago
}

export interface EnvioCliente extends Envio {
  calificacion: number | null
  codigoRecogida: string | null
  codigoEntrega: string | null
  origenTipoLugar: TipoLugar
  origenEdificio: string | null
  origenPiso: string | null
  origenApartamento: string | null
  origenIndicaciones: string | null
  destinoTipoLugar: TipoLugar
  destinoEdificio: string | null
  destinoPiso: string | null
  destinoApartamento: string | null
  destinoIndicaciones: string | null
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
  origenTipoLugar: TipoLugar | null
  origenEdificio: string | null
  origenPiso: string | null
  origenApartamento: string | null
  origenIndicaciones: string | null
  destinoTipoLugar: TipoLugar | null
  destinoEdificio: string | null
  destinoPiso: string | null
  destinoApartamento: string | null
  destinoIndicaciones: string | null
  metodoPago?: MetodoPago | null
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
  metodoPago: MetodoPago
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
  origenTipoLugar: TipoLugar
  origenEdificio: string | null
  origenPiso: string | null
  origenApartamento: string | null
  origenIndicaciones: string | null
  destinoTipoLugar: TipoLugar
  destinoEdificio: string | null
  destinoPiso: string | null
  destinoApartamento: string | null
  destinoIndicaciones: string | null
  metodoPago: MetodoPago
}

export interface DireccionesEnvio {
  direccionOrigen: string
  direccionDestino: string
}

export interface PuntoSeguimiento {
  latitud: number
  longitud: number
}

export interface SeguimientoEnvio {
  id: number
  estado: EstadoEnvio
  enCurso: boolean
  recogida: PuntoSeguimiento | null
  entrega: PuntoSeguimiento | null
  ubicacion: PuntoSeguimiento | null
  segundosDesdeActualizacion: number | null
  distanciaRestanteKm: number | null
  minutosRestantes: number | null
}

export interface PasoNavegacion {
  instruccion: string
  tipo: number
  distanciaMetros: number
  duracionSegundos: number
  latitud: number
  longitud: number
}

export interface RutaNavegacion {
  distanciaMetros: number
  duracionSegundos: number
  trazado: PuntoSeguimiento[]
  pasos: PasoNavegacion[]
}

export interface NavegacionEnvio {
  id: number
  estado: EstadoEnvio
  destino: 'Recogida' | 'Entrega'
  puntoDestino: PuntoSeguimiento
  ruta: RutaNavegacion
}

export interface Notificacion {
  id: number
  tipo: string
  titulo: string
  mensaje: string
  leida: boolean
  creadaEnUtc: string
}

export type EstadoSolicitud = 'Pendiente' | 'Aprobada' | 'Aplicada' | 'Rechazada'

export interface SolicitudPermiso {
  id: number
  solicitanteId: number
  permisoSolicitado: 'Repartidor' | 'Administrador'
  estado: EstadoSolicitud
  aprobadorId: number | null
  creadaEnUtc: string
  resueltaEnUtc: string | null
  motivoRechazo: string | null
}

export interface Documento {
  id: number
  nombre: string
  tipoContenido: string
  tamanoBytes: number
  subidoEnUtc: string
  propietarioId: number
}

export interface UsuarioListado {
  id: number
  correo: string
  rol: RolUsuario
  activada: boolean
  desactivado: boolean
}

export type EstadoCorreo = 'Pendiente' | 'Enviado' | 'Fallido'

export interface CorreoEnCola {
  id: number
  destinatario: string
  asunto: string
  estado: EstadoCorreo
  intentos: number
  creadoEnUtc: string
  ultimoIntentoEnUtc: string | null
  enviadoEnUtc: string | null
  ultimoError: string | null
}

export interface FilaReporteSolicitudes {
  estado: EstadoSolicitud
  cantidad: number
}

export interface FilaReporteRepartidores {
  repartidorId: number
  enviosEntregados: number
  totalKm: number
  totalGenerado: number
}

export interface RegistroAuditoria {
  id: number
  usuarioId: number
  accion: string
  entidad: 'SolicitudPermiso' | 'Documento' | 'Usuario'
  entidadId: number
  fechaUtc: string
  valorAnterior: string
  valorNuevo: string
}

export interface MensajeChat {
  id: number
  esMio: boolean
  autor: 'Cliente' | 'Repartidor'
  texto: string
  enviadoEnUtc: string
}

export interface ChatEnvio {
  puedeEscribir: boolean
  mensajes: MensajeChat[]
}
