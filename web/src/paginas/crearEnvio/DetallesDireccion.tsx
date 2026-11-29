import type { TipoLugar } from '../../api/tipos'
import { Campo } from '../../componentes/Campo'

interface PropiedadesDetallesDireccion {
  cual: 'recogida' | 'entrega'
  tipo: TipoLugar | null
  edificio: string
  piso: string
  apartamento: string
  indicaciones: string
  referencia: string
  alCambiarTipo: (tipo: TipoLugar) => void
  alCambiarEdificio: (valor: string) => void
  alCambiarPiso: (valor: string) => void
  alCambiarApartamento: (valor: string) => void
  alCambiarIndicaciones: (valor: string) => void
  alCambiarReferencia: (valor: string) => void
}

const TIPOS: { valor: TipoLugar; texto: string }[] = [
  { valor: 'Casa', texto: 'Casa' },
  { valor: 'Edificio', texto: 'Edificio' },
  { valor: 'Negocio', texto: 'Negocio' },
  { valor: 'Otro', texto: 'Otro' },
]

function IconoTipoLugar({ tipo }: { tipo: TipoLugar }) {
  return (
    <svg className="icono-lugar" viewBox="0 0 24 24" width="24" height="24" aria-hidden="true" focusable="false">
      {tipo === 'Casa' && (
        <>
          <path d="M3 11l9-7 9 7" />
          <path d="M5 10v10h14V10" />
          <path d="M9 20v-6h6v6" />
        </>
      )}
      {tipo === 'Edificio' && (
        <>
          <rect x="4" y="3" width="16" height="18" rx="1" />
          <path d="M8 7h2M14 7h2M8 11h2M14 11h2M8 15h2M14 15h2M10 21v-3h4v3" />
        </>
      )}
      {tipo === 'Negocio' && (
        <>
          <path d="M4 9h16l-1-5H5L4 9Z" />
          <path d="M5 9v11h14V9" />
          <path d="M9 20v-5h6v5" />
        </>
      )}
      {tipo === 'Otro' && (
        <>
          <circle cx="12" cy="12" r="8" />
          <circle cx="8" cy="12" r="1" fill="currentColor" stroke="none" />
          <circle cx="12" cy="12" r="1" fill="currentColor" stroke="none" />
          <circle cx="16" cy="12" r="1" fill="currentColor" stroke="none" />
        </>
      )}
    </svg>
  )
}

export function DetallesDireccion({
  cual,
  tipo,
  edificio,
  piso,
  apartamento,
  indicaciones,
  referencia,
  alCambiarTipo,
  alCambiarEdificio,
  alCambiarPiso,
  alCambiarApartamento,
  alCambiarIndicaciones,
  alCambiarReferencia,
}: PropiedadesDetallesDireccion) {
  const nombre = cual === 'recogida' ? 'la recogida' : 'la entrega'

  return (
    <>
      <fieldset className="grupo">
        <legend>Tipo de lugar de {nombre}</legend>
        <div className="tipos-lugar">
          {TIPOS.map((opcion) => (
            <label key={opcion.valor} className="opcion opcion--tipo">
              <input
                type="radio"
                name={`tipo-${cual}`}
                value={opcion.valor}
                checked={tipo === opcion.valor}
                onChange={() => alCambiarTipo(opcion.valor)}
              />
              <IconoTipoLugar tipo={opcion.valor} />
              <span>{opcion.texto}</span>
            </label>
          ))}
        </div>
      </fieldset>

      {tipo === 'Edificio' && (
        <>
          <Campo
            etiqueta={`Nombre del edificio de ${nombre}`}
            name={`${cual}Edificio`}
            maxLength={100}
            required
            placeholder="Torre Gaspar"
            value={edificio}
            onChange={(evento) => alCambiarEdificio(evento.target.value)}
          />
          <Campo
            etiqueta="Piso (opcional)"
            name={`${cual}Piso`}
            maxLength={20}
            placeholder="5"
            value={piso}
            onChange={(evento) => alCambiarPiso(evento.target.value)}
          />
          <Campo
            etiqueta="Apartamento (opcional)"
            name={`${cual}Apartamento`}
            maxLength={20}
            placeholder="5B"
            value={apartamento}
            onChange={(evento) => alCambiarApartamento(evento.target.value)}
          />
        </>
      )}

      <Campo
        etiqueta={`Dónde se encuentran en ${nombre} (opcional)`}
        name={`${cual}Indicaciones`}
        maxLength={150}
        placeholder="En el lobby, con el portero"
        ayuda="Ayuda al repartidor a ubicarte."
        value={indicaciones}
        onChange={(evento) => alCambiarIndicaciones(evento.target.value)}
      />

      <Campo
        etiqueta={`Referencia de ${nombre} (opcional)`}
        name={`${cual}Referencia`}
        maxLength={200}
        placeholder={cual === 'recogida' ? 'Casa con portón negro' : 'Oficina en el segundo piso'}
        value={referencia}
        onChange={(evento) => alCambiarReferencia(evento.target.value)}
      />
    </>
  )
}
