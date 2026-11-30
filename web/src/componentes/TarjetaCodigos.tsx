import type { EstadoEnvio } from '../api/tipos'

interface PropiedadesTarjetaCodigos {
  modalidad: string
  estado: EstadoEnvio
  codigoRecogida: string | null
  codigoEntrega: string | null
}

interface Paso {
  titulo: string
  codigo: string | null
  usado: boolean
  explicacion: string
}

function pasosDe({ modalidad, estado, codigoRecogida, codigoEntrega }: PropiedadesTarjetaCodigos): Paso[] {
  const recibe = modalidad === 'Recibir'
  const recogidaUsada = estado === 'EnRuta' || estado === 'Entregado'
  const entregaUsada = estado === 'Entregado'

  return [
    {
      titulo: 'Código de recogida',
      codigo: codigoRecogida,
      usado: recogidaUsada,
      explicacion: recibe
        ? 'Compártelo con quien entrega el paquete.'
        : 'Dáselo al repartidor cuando recoja el paquete.',
    },
    {
      titulo: 'Código de entrega',
      codigo: codigoEntrega,
      usado: entregaUsada,
      explicacion: recibe
        ? 'Dáselo al repartidor cuando te entregue el paquete.'
        : 'Compártelo con quien recibe el paquete. Se lo dirá al repartidor.',
    },
  ]
}

export function TarjetaCodigos(propiedades: PropiedadesTarjetaCodigos) {
  if (propiedades.estado === 'Entregado' || propiedades.estado === 'Cancelado') return null

  return (
    <section className="tarjeta" aria-labelledby="titulo-codigos">
      <h2 id="titulo-codigos">Códigos de confirmación</h2>
      <ul className="codigos">
        {pasosDe(propiedades).map((paso) => (
          <li key={paso.titulo} className="codigos__paso">
            <span className="codigos__titulo">{paso.titulo}</span>
            <span className={paso.usado ? 'codigos__valor codigos__valor--usado' : 'codigos__valor'}>
              {paso.usado ? 'Usado' : (paso.codigo ?? '----')}
            </span>
            <p className="tarjeta__apoyo">{paso.explicacion}</p>
          </li>
        ))}
      </ul>
    </section>
  )
}
