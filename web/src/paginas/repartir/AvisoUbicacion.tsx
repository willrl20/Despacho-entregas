import '../../estilos/seguimiento.css'
import type { UbicacionCompartida } from './useCompartirUbicacion'

const TEXTOS: Record<Exclude<UbicacionCompartida['estado'], 'apagado' | 'compartiendo'>, { titulo: string; texto: string }> = {
  pidiendo: {
    titulo: 'Activando tu ubicación',
    texto: 'Si el navegador te pregunta, elige Permitir para que el cliente vea por dónde vas.',
  },
  denegado: {
    titulo: 'El cliente no puede ver por dónde vas',
    texto: 'El navegador no tiene permiso para usar tu ubicación. Actívalo en los permisos del sitio y recarga la página.',
  },
  inseguro: {
    titulo: 'El cliente no puede ver por dónde vas',
    texto: 'El navegador solo comparte la ubicación cuando DashGo se abre con una dirección https.',
  },
  'sin-soporte': {
    titulo: 'El cliente no puede ver por dónde vas',
    texto: 'Este navegador no puede compartir tu ubicación. Prueba con Chrome o Safari.',
  },
  error: {
    titulo: 'No pudimos leer tu ubicación',
    texto: 'Revisa que la ubicación del teléfono esté encendida. Lo seguimos intentando.',
  },
}

export function AvisoUbicacion({ ubicacion }: { ubicacion: UbicacionCompartida }) {
  const { estado, fallaEnvio, pantallaEncendida } = ubicacion
  if (estado === 'apagado') return null

  if (estado === 'compartiendo') {
    return (
      <div className={`ubicacion-viva ${fallaEnvio ? 'ubicacion-viva--alerta' : 'ubicacion-viva--activa'}`} role="status">
        <span className="ubicacion-viva__punto" aria-hidden="true" />
        <div className="ubicacion-viva__texto">
          <p className="ubicacion-viva__titulo">Compartiendo tu ubicación con el cliente</p>
          {fallaEnvio ? (
            <p>No se pudo enviar la última ubicación. Revisa tu conexión; lo intentamos de nuevo en unos segundos.</p>
          ) : (
            <p>
              {pantallaEncendida
                ? 'La pantalla se queda encendida mientras tengas esta entrega abierta.'
                : 'Deja DashGo abierto y la pantalla encendida mientras haces la entrega.'}
            </p>
          )}
        </div>
      </div>
    )
  }

  const { titulo, texto } = TEXTOS[estado]
  const alerta = estado !== 'pidiendo'

  return (
    <div className={`ubicacion-viva${alerta ? ' ubicacion-viva--alerta' : ''}`} role={alerta ? 'alert' : 'status'}>
      <span className="ubicacion-viva__punto" aria-hidden="true" />
      <div className="ubicacion-viva__texto">
        <p className="ubicacion-viva__titulo">{titulo}</p>
        <p>{texto}</p>
      </div>
    </div>
  )
}
