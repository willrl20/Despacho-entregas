import { useId, useState, type FormEvent } from 'react'
import { mensajeDeError } from '../api/cliente'
import { calificarEnvio } from '../api/envios'
import '../estilos/calificaciones.css'
import { ESTRELLAS, textoEstrellas } from '../utilidades/calificacion'
import { Boton } from './Boton'
import { Estrellas, IconoEstrella } from './Estrellas'
import { Mensaje } from './Mensaje'

const LARGO_COMENTARIO = 300

const TEXTO_ELEGIDA: Record<number, string> = {
  1: 'Muy mala',
  2: 'Mala',
  3: 'Regular',
  4: 'Buena',
  5: 'Excelente',
}

interface PropiedadesCalificar {
  idEnvio: number
  calificacion: number | null
  alCalificar: () => void
}

export function CalificarEnvio({ idEnvio, calificacion, alCalificar }: PropiedadesCalificar) {
  const [elegida, setElegida] = useState<number | null>(null)
  const [comentario, setComentario] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [gracias, setGracias] = useState<string | null>(null)
  const idComentario = useId()

  if (calificacion !== null) {
    return (
      <section className="tarjeta calificar" aria-labelledby="titulo-calificacion">
        <h2 id="titulo-calificacion">Tu calificación</h2>
        <Mensaje tipo="exito" texto={gracias} />
        <p className="calificar__hecha">
          <Estrellas valor={calificacion} />
          <span>Le diste {textoEstrellas(calificacion)} al repartidor.</span>
        </p>
      </section>
    )
  }

  async function enviar(evento: FormEvent) {
    evento.preventDefault()
    if (elegida === null) {
      setError('Elige de 1 a 5 estrellas.')
      return
    }
    setError(null)
    setEnviando(true)
    try {
      const respuesta = await calificarEnvio(idEnvio, elegida, comentario)
      setGracias(respuesta.mensaje)
      alCalificar()
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <section className="tarjeta calificar" aria-labelledby="titulo-calificacion">
      <h2 id="titulo-calificacion">Califica al repartidor</h2>
      <form className="formulario" onSubmit={enviar} noValidate>
        <fieldset className="calificar__estrellas">
          <legend>¿Cómo te fue con la entrega?</legend>
          <div className="calificar__opciones">
            {ESTRELLAS.map((n) => (
              <label key={n} className="calificar__opcion">
                <input
                  className="solo-lector"
                  type="radio"
                  name={`estrellas-${idEnvio}`}
                  value={n}
                  checked={elegida === n}
                  onChange={() => setElegida(n)}
                />
                <IconoEstrella llena={elegida !== null && n <= elegida} />
                <span className="solo-lector">{textoEstrellas(n)}</span>
              </label>
            ))}
          </div>
          <p className="calificar__elegida" aria-live="polite">
            {elegida !== null ? TEXTO_ELEGIDA[elegida] : 'Toca una estrella'}
          </p>
        </fieldset>

        <div className="campo-texto">
          <label htmlFor={idComentario}>Comentario (opcional)</label>
          <textarea
            id={idComentario}
            value={comentario}
            maxLength={LARGO_COMENTARIO}
            onChange={(e) => setComentario(e.target.value)}
          />
        </div>

        <Mensaje tipo="error" texto={error} />
        <Boton type="submit" variante="principal" cargando={enviando}>
          Enviar calificación
        </Boton>
      </form>
    </section>
  )
}
