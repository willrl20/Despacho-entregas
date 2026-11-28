interface PropiedadesIndicadorPasos {
  nombres: string[]
  actual: number
}

export function IndicadorPasos({ nombres, actual }: PropiedadesIndicadorPasos) {
  return (
    <ol className="pasos" aria-label={`Paso ${actual} de ${nombres.length}`}>
      {nombres.map((nombre, indice) => {
        const numero = indice + 1
        const situacion = numero < actual ? 'hecho' : numero === actual ? 'actual' : 'siguiente'
        return (
          <li key={nombre} className={`pasos__paso pasos__paso--${situacion}`} aria-current={situacion === 'actual' ? 'step' : undefined}>
            <span className="pasos__numero">{numero}</span>
            <span className="pasos__nombre">
              {nombre}
              {situacion === 'hecho' && <span className="solo-lector"> (completado)</span>}
            </span>
          </li>
        )
      })}
    </ol>
  )
}
