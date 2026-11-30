import { useCallback, useEffect, useRef } from 'react'

const ESPERA_MAXIMA_MS = 1600

export function LanzamientoCaja({ alTerminar }: { alTerminar: () => void }) {
  const terminado = useRef(false)
  const ultimo = useRef(alTerminar)

  useEffect(() => {
    ultimo.current = alTerminar
  })

  const terminar = useCallback(() => {
    if (terminado.current) return
    terminado.current = true
    ultimo.current()
  }, [])

  useEffect(() => {
    const temporizador = window.setTimeout(terminar, ESPERA_MAXIMA_MS)
    return () => window.clearTimeout(temporizador)
  }, [terminar])

  return (
    <div className="lanzamiento" role="status">
      <img
        className="lanzamiento__caja"
        src="/dashgo-simbolo.svg"
        alt=""
        width={112}
        height={104}
        onAnimationEnd={terminar}
      />
      <p className="lanzamiento__texto">Envío creado</p>
    </div>
  )
}
