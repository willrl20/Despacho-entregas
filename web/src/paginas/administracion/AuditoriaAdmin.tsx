import { useCallback, useState, type FormEvent } from 'react'
import { listarAuditoria, listarUsuarios, type FiltrosAuditoria } from '../../api/administracion'
import type { RegistroAuditoria } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { Campo } from '../../componentes/Campo'
import { Mensaje } from '../../componentes/Mensaje'
import { useCarga } from '../../componentes/useCarga'
import { formatearFechaHora } from '../../utilidades/formato'

const ACCIONES: Record<string, string> = {
  AprobarSolicitud: 'Aprobó una solicitud',
  RechazarSolicitud: 'Rechazó una solicitud',
  SubirDocumento: 'Subió un documento',
  EliminarDocumento: 'Eliminó un documento',
  CambiarRol: 'Cambió el tipo de cuenta',
  DesactivarUsuario: 'Desactivó una cuenta',
  ReactivarUsuario: 'Reactivó una cuenta',
  ForzarRestablecimiento: 'Pidió cambiar la contraseña',
  RestablecerContrasena: 'Restableció la contraseña',
}

const ENTIDADES: Record<RegistroAuditoria['entidad'], string> = {
  SolicitudPermiso: 'Solicitud',
  Documento: 'Documento',
  Usuario: 'Usuario',
}

export function AuditoriaAdmin() {
  const [usuarioId, setUsuarioId] = useState('')
  const [entidad, setEntidad] = useState('')
  const [desde, setDesde] = useState('')
  const [hasta, setHasta] = useState('')
  const [filtros, setFiltros] = useState<FiltrosAuditoria>({})

  const cargar = useCallback(async () => {
    const [registros, usuarios] = await Promise.all([listarAuditoria(filtros), listarUsuarios()])
    return { registros, usuarios }
  }, [filtros])
  const { datos, error } = useCarga(cargar)

  function filtrar(evento: FormEvent) {
    evento.preventDefault()
    setFiltros({ usuarioId: usuarioId || undefined, entidad: entidad || undefined, desde: desde || undefined, hasta: hasta || undefined })
  }

  const correoDe = (id: number) => datos?.usuarios.find((u) => u.id === id)?.correo ?? `Usuario ${id}`

  return (
    <>
      <p className="tarjeta__apoyo">Todo lo importante que pasa en DashGo queda aquí. Nadie lo puede editar ni borrar.</p>
      <form className="filtros" onSubmit={filtrar}>
        <label className="selector">
          <span>Quién</span>
          <select value={usuarioId} onChange={(e) => setUsuarioId(e.target.value)}>
            <option value="">Todos</option>
            {datos?.usuarios.map((u) => (
              <option key={u.id} value={u.id}>
                {u.correo}
              </option>
            ))}
          </select>
        </label>
        <label className="selector">
          <span>Sobre qué</span>
          <select value={entidad} onChange={(e) => setEntidad(e.target.value)}>
            <option value="">Todo</option>
            <option value="SolicitudPermiso">Solicitudes</option>
            <option value="Documento">Documentos</option>
            <option value="Usuario">Usuarios</option>
          </select>
        </label>
        <Campo etiqueta="Desde" type="date" value={desde} onChange={(e) => setDesde(e.target.value)} />
        <Campo etiqueta="Hasta" type="date" value={hasta} onChange={(e) => setHasta(e.target.value)} />
        <Boton type="submit" variante="principal">
          Filtrar
        </Boton>
      </form>

      <Mensaje tipo="error" texto={error} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos?.registros.length === 0 && <p className="tarjeta__apoyo">No hay registros con esos filtros.</p>}

      {datos && datos.registros.length > 0 && (
        <ul className="lista-tarjetas">
          {datos.registros.map((registro) => (
            <li key={registro.id}>
              <div className="fila-titulo">
                <h2>
                  {correoDe(registro.usuarioId)}: {ACCIONES[registro.accion] ?? registro.accion}
                </h2>
                <span className="tarjeta__apoyo">{formatearFechaHora(registro.fechaUtc)}</span>
              </div>
              <dl className="datos-cortos">
                <dt>{ENTIDADES[registro.entidad] ?? registro.entidad}</dt>
                <dd>
                  {registro.entidad === 'Usuario' ? correoDe(registro.entidadId) : `Número ${registro.entidadId}`}
                </dd>
                <dt>Antes</dt>
                <dd>{registro.valorAnterior}</dd>
                <dt>Después</dt>
                <dd>{registro.valorNuevo}</dd>
              </dl>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
