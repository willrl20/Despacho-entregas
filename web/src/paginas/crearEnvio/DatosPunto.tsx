import { Campo } from '../../componentes/Campo'
import type { Punto } from '../../utilidades/geo'
import { useDireccionPunto } from './useDireccionPunto'

interface PropiedadesDatosPunto {
  numero: '1' | '2'
  nombre: string
  clase: 'recogida' | 'entrega'
  punto: Punto | null
  referencia: string
  nombreCampo: string
  alCambiarReferencia: (valor: string) => void
}

const SIN_DIRECCION = 'Punto marcado en el mapa'

export function DatosPunto({
  numero,
  nombre,
  clase,
  punto,
  referencia,
  nombreCampo,
  alCambiarReferencia,
}: PropiedadesDatosPunto) {
  const { cargando, direccion } = useDireccionPunto(punto)

  return (
    <section className="punto" aria-label={nombre}>
      <h3 className="punto__titulo">
        <span className={`leyenda__punto leyenda__punto--${clase}`} aria-hidden="true">
          {numero}
        </span>
        {nombre}
      </h3>
      <p className="punto__direccion" aria-live="polite">
        {!punto && `Todavía no marcaste ${nombre === 'Recogida' ? 'la recogida' : 'la entrega'}.`}
        {punto && cargando && 'Buscando dirección...'}
        {punto && !cargando && (direccion ?? SIN_DIRECCION)}
      </p>
      <Campo
        etiqueta={`Referencia de ${nombre === 'Recogida' ? 'la recogida' : 'la entrega'} (opcional)`}
        name={nombreCampo}
        maxLength={200}
        placeholder={clase === 'recogida' ? 'Casa con portón negro' : 'Oficina en el segundo piso'}
        value={referencia}
        onChange={(evento) => alCambiarReferencia(evento.target.value)}
      />
    </section>
  )
}
