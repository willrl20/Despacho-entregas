import type { TamanoPaquete } from '../api/tipos'

const LADOS: Record<TamanoPaquete, number> = {
  Pequeno: 22,
  Mediano: 36,
  Grande: 50,
}

export function CajaTamano({ tamano }: { tamano: TamanoPaquete }) {
  const lado = LADOS[tamano]
  const x = (64 - lado) / 2
  const y = 60 - lado

  return (
    <svg className="caja-tamano" viewBox="0 0 64 64" width="64" height="64" aria-hidden="true" focusable="false">
      <rect x={x} y={y} width={lado} height={lado} rx="3" fill="none" stroke="currentColor" strokeWidth="3" />
      <rect x={32 - 3} y={y} width="6" height={lado} fill="currentColor" opacity="0.35" />
    </svg>
  )
}
