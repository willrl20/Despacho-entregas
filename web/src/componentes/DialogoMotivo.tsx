import { useEffect, useId, useRef, useState } from 'react'
import { Boton } from './Boton'
import { Mensaje } from './Mensaje'

interface PropiedadesDialogoMotivo {
  abierto: boolean
  titulo: string
  texto: string
  etiqueta: string
  textoConfirmar: string
  cargando: boolean
  error: string | null
  alConfirmar: (motivo: string) => void
  alCerrar: () => void
}

export function DialogoMotivo({
  abierto,
  titulo,
  texto,
  etiqueta,
  textoConfirmar,
  cargando,
  error,
  alConfirmar,
  alCerrar,
}: PropiedadesDialogoMotivo) {
  const referencia = useRef<HTMLDialogElement>(null)
  const idTitulo = useId()
  const idCampo = useId()
  const [motivo, setMotivo] = useState('')

  useEffect(() => {
    const dialogo = referencia.current
    if (!dialogo) return
    if (abierto && !dialogo.open) dialogo.showModal()
    if (!abierto && dialogo.open) dialogo.close()
  }, [abierto])

  function cerrar() {
    setMotivo('')
    alCerrar()
  }

  return (
    <dialog ref={referencia} className="dialogo" aria-labelledby={idTitulo} onClose={cerrar}>
      <form
        className="dialogo__contenido"
        onSubmit={(evento) => {
          evento.preventDefault()
          alConfirmar(motivo.trim())
        }}
      >
        <h2 id={idTitulo}>{titulo}</h2>
        <p>{texto}</p>
        <div className="campo-texto">
          <label htmlFor={idCampo}>{etiqueta}</label>
          <textarea id={idCampo} value={motivo} maxLength={500} onChange={(e) => setMotivo(e.target.value)} />
        </div>
        <Mensaje tipo="error" texto={error} />
        <div className="dialogo__acciones">
          <Boton variante="secundario" disabled={cargando} onClick={cerrar}>
            No rechazar
          </Boton>
          <Boton type="submit" variante="principal" cargando={cargando} disabled={motivo.trim() === ''}>
            {textoConfirmar}
          </Boton>
        </div>
      </form>
    </dialog>
  )
}
