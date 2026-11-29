import { useCallback, useState, type FormEvent } from 'react'
import { listarUsuarios, reporteRepartidores, reporteSolicitudes } from '../../api/administracion'
import type { EstadoSolicitud } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { Campo } from '../../componentes/Campo'
import { Mensaje } from '../../componentes/Mensaje'
import { useCarga } from '../../componentes/useCarga'
import { fechaParaCampo, formatearDistancia, formatearPrecio } from '../../utilidades/formato'

const ESTADOS: { estado: EstadoSolicitud; texto: string }[] = [
  { estado: 'Pendiente', texto: 'Pendientes' },
  { estado: 'Aplicada', texto: 'Aprobadas' },
  { estado: 'Rechazada', texto: 'Rechazadas' },
]

function primerDiaDelMes(): string {
  const hoy = new Date()
  return fechaParaCampo(new Date(hoy.getFullYear(), hoy.getMonth(), 1))
}

export function ReportesAdmin() {
  const [desde, setDesde] = useState(primerDiaDelMes)
  const [hasta, setHasta] = useState(() => fechaParaCampo(new Date()))
  const [rango, setRango] = useState({ desde, hasta })

  const cargar = useCallback(async () => {
    const [solicitudes, repartidores, usuarios] = await Promise.all([
      reporteSolicitudes(rango.desde, rango.hasta),
      reporteRepartidores(rango.desde, rango.hasta),
      listarUsuarios(),
    ])
    return { solicitudes, repartidores, usuarios }
  }, [rango])
  const { datos, error } = useCarga(cargar)

  function consultar(evento: FormEvent) {
    evento.preventDefault()
    setRango({ desde, hasta })
  }

  const cantidad = (estado: EstadoSolicitud) =>
    datos?.solicitudes
      .filter((f) => f.estado === estado || (estado === 'Aplicada' && f.estado === 'Aprobada'))
      .reduce((total, f) => total + f.cantidad, 0) ?? 0
  const totalSolicitudes = datos?.solicitudes.reduce((total, f) => total + f.cantidad, 0) ?? 0
  const correoDe = (id: number) => datos?.usuarios.find((u) => u.id === id)?.correo ?? `Usuario ${id}`
  const repartidores = [...(datos?.repartidores ?? [])].sort((a, b) => b.enviosEntregados - a.enviosEntregados)

  return (
    <>
      <form className="filtros" onSubmit={consultar}>
        <Campo etiqueta="Desde" type="date" value={desde} onChange={(e) => setDesde(e.target.value)} required />
        <Campo etiqueta="Hasta" type="date" value={hasta} onChange={(e) => setHasta(e.target.value)} required />
        <Boton type="submit" variante="principal">
          Ver reporte
        </Boton>
      </form>

      <Mensaje tipo="error" texto={error} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos && (
        <>
          <section className="tarjeta" aria-labelledby="titulo-reporte-solicitudes">
            <h2 id="titulo-reporte-solicitudes">Solicitudes de permiso</h2>
            <dl className="cifras">
              <div>
                <dt>Recibidas</dt>
                <dd>{totalSolicitudes}</dd>
              </div>
              {ESTADOS.map(({ estado, texto }) => (
                <div key={estado}>
                  <dt>{texto}</dt>
                  <dd>{cantidad(estado)}</dd>
                </div>
              ))}
            </dl>
          </section>

          <section className="tarjeta" aria-labelledby="titulo-reporte-repartidores">
            <h2 id="titulo-reporte-repartidores">Repartidores</h2>
            <p className="tarjeta__apoyo">Envíos entregados en esas fechas, kilómetros recorridos y dinero generado.</p>
            {repartidores.length === 0 ? (
              <p>Nadie entregó envíos en esas fechas.</p>
            ) : (
              <ul className="lista-tarjetas">
                {repartidores.map((fila) => (
                  <li key={fila.repartidorId}>
                    <h3>{correoDe(fila.repartidorId)}</h3>
                    <dl className="datos-cortos">
                      <dt>Entregas</dt>
                      <dd>{fila.enviosEntregados}</dd>
                      <dt>Recorrido</dt>
                      <dd>{formatearDistancia(fila.totalKm)}</dd>
                      <dt>Generado</dt>
                      <dd>{formatearPrecio(fila.totalGenerado)}</dd>
                    </dl>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </>
      )}
    </>
  )
}
