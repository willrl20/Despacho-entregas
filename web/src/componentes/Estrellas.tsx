import { ESTRELLAS, textoEstrellas } from '../utilidades/calificacion'

const RUTA_ESTRELLA = 'M12 2.8l2.8 5.8 6.3.9-4.6 4.4 1.1 6.3L12 17.2l-5.6 3 1.1-6.3-4.6-4.4 6.3-.9z'

export function IconoEstrella({ llena }: { llena: boolean }) {
  return (
    <svg className={`estrella${llena ? ' estrella--llena' : ''}`} viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      <path d={RUTA_ESTRELLA} />
    </svg>
  )
}

// Solo para mostrar (por ejemplo, la calificación que ya diste). Para elegir se usa CalificarEnvio.
export function Estrellas({ valor }: { valor: number }) {
  return (
    <span className="estrellas" role="img" aria-label={`${textoEstrellas(valor)} de 5`}>
      {ESTRELLAS.map((n) => (
        <IconoEstrella key={n} llena={n <= Math.round(valor)} />
      ))}
    </span>
  )
}
