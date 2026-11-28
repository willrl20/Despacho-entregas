import type { ModalidadEnvio } from '../../api/tipos'

interface PropiedadesPasoModalidad {
  valor: ModalidadEnvio | null
  alElegir: (valor: ModalidadEnvio) => void
}

const OPCIONES: { valor: ModalidadEnvio; titulo: string; descripcion: string }[] = [
  { valor: 'Enviar', titulo: 'Enviar', descripcion: 'Yo entrego un paquete para que lo lleven.' },
  { valor: 'Recibir', titulo: 'Recibir', descripcion: 'Me traen algo a mí.' },
]

export function PasoModalidad({ valor, alElegir }: PropiedadesPasoModalidad) {
  return (
    <fieldset className="grupo">
      <legend className="solo-lector">¿Enviar o recibir?</legend>
      {OPCIONES.map((opcion) => (
        <label key={opcion.valor} className="opcion opcion--grande">
          <input
            type="radio"
            name="modalidad"
            value={opcion.valor}
            checked={valor === opcion.valor}
            onChange={() => alElegir(opcion.valor)}
          />
          <span className="opcion__texto">
            <strong>{opcion.titulo}</strong>
            <span>{opcion.descripcion}</span>
          </span>
        </label>
      ))}
    </fieldset>
  )
}
