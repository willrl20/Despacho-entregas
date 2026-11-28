import { useEffect, useId, useRef, useState, type FormEvent } from 'react'
import { Boton } from './Boton'
import { Mensaje } from './Mensaje'

const DIGITOS_CODIGO = 4

interface PropiedadesDialogoCodigo {
  abierto: boolean
  titulo: string
  texto: string
  error: string | null
  cargando: boolean
  alConfirmar: (codigo: string) => void
  alCerrar: () => void
}

interface PropiedadesFormulario {
  idTitulo: string
  titulo: string
  texto: string
  error: string | null
  cargando: boolean
  alConfirmar: (codigo: string) => void
  alCerrar: () => void
}

function FormularioCodigo({ idTitulo, titulo, texto, error, cargando, alConfirmar, alCerrar }: PropiedadesFormulario) {
  const [codigo, setCodigo] = useState('')
  const idCampo = useId()
  const completo = codigo.length === DIGITOS_CODIGO

  function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    if (completo && !cargando) alConfirmar(codigo)
  }

  return (
    <form className="dialogo__contenido" onSubmit={enviar}>
      <h2 id={idTitulo}>{titulo}</h2>
      <p>{texto}</p>
      <div className="campo">
        <label htmlFor={idCampo}>Código de 4 dígitos</label>
        <input
          id={idCampo}
          className="campo-codigo"
          type="text"
          inputMode="numeric"
          autoComplete="one-time-code"
          pattern="[0-9]*"
          maxLength={DIGITOS_CODIGO}
          value={codigo}
          onChange={(evento) => setCodigo(evento.target.value.replace(/\D/g, '').slice(0, DIGITOS_CODIGO))}
        />
      </div>
      <Mensaje tipo="error" texto={error} />
      <div className="dialogo__acciones">
        <Boton variante="secundario" disabled={cargando} onClick={alCerrar}>
          Volver
        </Boton>
        <Boton variante="principal" type="submit" cargando={cargando} disabled={!completo}>
          Confirmar
        </Boton>
      </div>
    </form>
  )
}

export function DialogoCodigo({ abierto, titulo, texto, error, cargando, alConfirmar, alCerrar }: PropiedadesDialogoCodigo) {
  const referencia = useRef<HTMLDialogElement>(null)
  const idTitulo = useId()

  useEffect(() => {
    const dialogo = referencia.current
    if (!dialogo) return
    if (abierto && !dialogo.open) dialogo.showModal()
    if (!abierto && dialogo.open) dialogo.close()
  }, [abierto])

  return (
    <dialog ref={referencia} className="dialogo" aria-labelledby={idTitulo} onClose={alCerrar}>
      {abierto && (
        <FormularioCodigo
          idTitulo={idTitulo}
          titulo={titulo}
          texto={texto}
          error={error}
          cargando={cargando}
          alConfirmar={alConfirmar}
          alCerrar={alCerrar}
        />
      )}
    </dialog>
  )
}
