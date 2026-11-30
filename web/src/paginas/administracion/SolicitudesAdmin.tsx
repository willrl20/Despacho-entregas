import { useCallback, useState } from 'react'
import { listarUsuarios } from '../../api/administracion'
import { mensajeDeError } from '../../api/cliente'
import { listarDocumentos } from '../../api/documentos'
import { aprobarSolicitud, listarSolicitudesPendientes, rechazarSolicitud } from '../../api/solicitudes'
import type { SolicitudPermiso } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { DialogoConfirmar } from '../../componentes/DialogoConfirmar'
import { DialogoMotivo } from '../../componentes/DialogoMotivo'
import { Mensaje } from '../../componentes/Mensaje'
import { useCarga } from '../../componentes/useCarga'
import { formatearFechaHora } from '../../utilidades/formato'
import { PREFIJO_VEHICULO, REQUISITOS, documentoDe } from '../../utilidades/requisitosRepartidor'
import { VistaDocumento } from './VistaDocumento'

type Accion = { tipo: 'aprobar' | 'rechazar'; solicitud: SolicitudPermiso } | null

export function SolicitudesAdmin() {
  const cargar = useCallback(async () => {
    const [solicitudes, usuarios, documentos] = await Promise.all([
      listarSolicitudesPendientes(),
      listarUsuarios(),
      listarDocumentos(),
    ])
    return { solicitudes, usuarios, documentos }
  }, [])
  const { datos, error, recargar } = useCarga(cargar)
  const [accion, setAccion] = useState<Accion>(null)
  const [procesando, setProcesando] = useState(false)
  const [errorAccion, setErrorAccion] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  async function confirmar(motivo?: string) {
    if (!accion) return
    setProcesando(true)
    setErrorAccion(null)
    try {
      const respuesta =
        accion.tipo === 'aprobar'
          ? await aprobarSolicitud(accion.solicitud.id)
          : await rechazarSolicitud(accion.solicitud.id, motivo ?? '')
      setAviso(respuesta.mensaje)
      setAccion(null)
      recargar()
    } catch (fallo) {
      setErrorAccion(mensajeDeError(fallo))
      // El diálogo de aprobar no muestra errores: se cierra y el error sale arriba.
      if (accion.tipo === 'aprobar') setAccion(null)
    } finally {
      setProcesando(false)
    }
  }

  function cerrar() {
    setAccion(null)
  }

  function abrir(nueva: Accion) {
    setErrorAccion(null)
    setAviso(null)
    setAccion(nueva)
  }

  const correoDe = (id: number) => datos?.usuarios.find((u) => u.id === id)?.correo ?? `Usuario ${id}`
  const solicitante = accion ? correoDe(accion.solicitud.solicitanteId) : ''

  return (
    <>
      <Mensaje tipo="exito" texto={aviso} />
      <Mensaje tipo="error" texto={error ?? (accion ? null : errorAccion)} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos?.solicitudes.length === 0 && (
        <section className="pagina__vacia">
          <p>No hay solicitudes pendientes.</p>
        </section>
      )}

      {datos && datos.solicitudes.length > 0 && (
        <ul className="lista-tarjetas">
          {datos.solicitudes.map((solicitud) => {
            const propios = datos.documentos.filter((d) => d.propietarioId === solicitud.solicitanteId)
            const vehiculo = propios.find((d) => d.nombre.startsWith(PREFIJO_VEHICULO))
            const faltantes = REQUISITOS.filter((r) => !documentoDe(propios, r.nombre)).map((r) => r.nombre)
            if (!vehiculo) faltantes.push('Datos del vehículo')
            const esRepartidor = solicitud.permisoSolicitado === 'Repartidor'

            return (
              <li key={solicitud.id}>
                <div className="fila-titulo">
                  <h2>{correoDe(solicitud.solicitanteId)}</h2>
                  <span className="tarjeta__apoyo">{formatearFechaHora(solicitud.creadaEnUtc)}</span>
                </div>
                <p>Pide el permiso de {esRepartidor ? 'repartidor' : 'administrador'}.</p>

                {esRepartidor && vehiculo && (
                  <p>
                    <strong>Vehículo:</strong> {vehiculo.nombre.slice(PREFIJO_VEHICULO.length).replace(/\.txt$/, '')}
                  </p>
                )}

                {esRepartidor && faltantes.length > 0 && (
                  <p className="mensaje mensaje--error">Le falta: {faltantes.join(', ')}.</p>
                )}

                {propios.length > 0 ? (
                  <ul className="archivos" aria-label="Documentos">
                    {propios
                      .filter((d) => d !== vehiculo)
                      .map((documento) => (
                        <VistaDocumento key={documento.id} documento={documento} />
                      ))}
                  </ul>
                ) : (
                  <p className="tarjeta__apoyo">No ha subido documentos.</p>
                )}

                <div className="acciones-fila">
                  <Boton variante="principal" onClick={() => abrir({ tipo: 'aprobar', solicitud })}>
                    Aprobar
                  </Boton>
                  <Boton onClick={() => abrir({ tipo: 'rechazar', solicitud })}>Rechazar</Boton>
                </div>
              </li>
            )
          })}
        </ul>
      )}

      <DialogoConfirmar
        abierto={accion?.tipo === 'aprobar'}
        titulo="¿Aprobar la solicitud?"
        texto={`${solicitante} recibirá el permiso y podrá ${accion?.solicitud.permisoSolicitado === 'Repartidor' ? 'aceptar envíos' : 'administrar DashGo'}. Le avisaremos en Notificaciones.`}
        textoConfirmar="Aprobar"
        textoConservar="Volver"
        cargando={procesando}
        alConfirmar={() => confirmar()}
        alCerrar={cerrar}
        confirmarPrincipal
      />

      <DialogoMotivo
        abierto={accion?.tipo === 'rechazar'}
        titulo="Rechazar la solicitud"
        texto={`Escribe por qué. ${solicitante} lo verá para poder corregirlo y pedirlo de nuevo.`}
        etiqueta="Motivo del rechazo"
        textoConfirmar="Rechazar"
        cargando={procesando}
        error={accion?.tipo === 'rechazar' ? errorAccion : null}
        alConfirmar={(motivo) => confirmar(motivo)}
        alCerrar={cerrar}
      />
    </>
  )
}
