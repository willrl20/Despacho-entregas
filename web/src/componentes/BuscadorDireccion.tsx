import { useState, type KeyboardEvent } from 'react'
import { mensajeDeError } from '../api/cliente'
import { buscarDirecciones } from '../api/direcciones'
import type { LugarEncontrado } from '../api/tipos'
import { Boton } from './Boton'
import { Campo } from './Campo'
import type { CualPunto } from './MapaPuntos'
import { Mensaje } from './Mensaje'

interface PropiedadesBuscadorDireccion {
  objetivo: CualPunto
  alCambiarObjetivo: (objetivo: CualPunto) => void
  alElegir: (lugar: LugarEncontrado) => void
}

const LARGO_MINIMO = 3
const MENSAJE_MUY_CORTO = 'Escribe al menos 3 caracteres para buscar una dirección.'
const MENSAJE_SIN_RESULTADOS = 'No encontramos esa dirección. Busca la calle o el sector, o toca el mapa.'
const AYUDA_BUSQUEDA = 'Busca la calle o el sector y después toca el mapa en el lugar exacto.'
const ID_AYUDA_BUSQUEDA = 'ayuda-busqueda-direccion'

export function BuscadorDireccion({ objetivo, alCambiarObjetivo, alElegir }: PropiedadesBuscadorDireccion) {
  const [texto, setTexto] = useState('')
  const [resultados, setResultados] = useState<LugarEncontrado[] | null>(null)
  const [buscando, setBuscando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function buscar() {
    const buscado = texto.trim()
    setResultados(null)

    if (buscado.length < LARGO_MINIMO) {
      setError(MENSAJE_MUY_CORTO)
      return
    }

    setError(null)
    setBuscando(true)
    try {
      setResultados(await buscarDirecciones(buscado))
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setBuscando(false)
    }
  }

  function alPresionarTecla(evento: KeyboardEvent<HTMLInputElement>) {
    if (evento.key !== 'Enter' || evento.nativeEvent.isComposing) return
    evento.preventDefault()
    if (!buscando) void buscar()
  }

  function elegir(lugar: LugarEncontrado) {
    alElegir(lugar)
    setResultados(null)
  }

  return (
    <div className="buscador">
      <fieldset className="buscador__objetivo">
        <legend>Buscar dirección para</legend>
        <label className="opcion opcion--compacta">
          <input
            type="radio"
            name="objetivoBusqueda"
            value="origen"
            checked={objetivo === 'origen'}
            onChange={() => alCambiarObjetivo('origen')}
          />
          <span>Recogida</span>
        </label>
        <label className="opcion opcion--compacta">
          <input
            type="radio"
            name="objetivoBusqueda"
            value="destino"
            checked={objetivo === 'destino'}
            onChange={() => alCambiarObjetivo('destino')}
          />
          <span>Entrega</span>
        </label>
      </fieldset>

      <div className="buscador__fila">
        <div className="buscador__campo">
          <Campo
            etiqueta="Buscar dirección"
            type="search"
            name="busquedaDireccion"
            autoComplete="off"
            maxLength={200}
            aria-describedby={ID_AYUDA_BUSQUEDA}
            placeholder="Torre Gaspar Polanco, Avenida Gaspar Polanco"
            value={texto}
            onChange={(evento) => setTexto(evento.target.value)}
            onKeyDown={alPresionarTecla}
          />
        </div>
        <Boton cargando={buscando} onClick={() => void buscar()}>
          Buscar
        </Boton>
      </div>

      <p id={ID_AYUDA_BUSQUEDA} className="campo__ayuda">
        {AYUDA_BUSQUEDA}
      </p>

      {buscando && (
        <p role="status" className="campo__ayuda">
          Buscando...
        </p>
      )}

      <Mensaje tipo="error" texto={error} />

      {resultados !== null && resultados.length === 0 && (
        <p role="status" className="buscador__vacio">
          {MENSAJE_SIN_RESULTADOS}
        </p>
      )}

      {resultados !== null && resultados.length > 0 && (
        <ul className="resultados" aria-label="Resultados de la búsqueda">
          {resultados.map((lugar) => (
            <li key={`${lugar.latitud},${lugar.longitud},${lugar.direccion}`}>
              <button type="button" className="resultado" onClick={() => elegir(lugar)}>
                {lugar.direccion}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
