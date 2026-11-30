import { useCallback, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { mensajeDeError } from '../api/cliente'
import { eliminarDocumento, listarDocumentos, subirDocumento } from '../api/documentos'
import { crearSolicitudPermiso, listarMisSolicitudes } from '../api/solicitudes'
import type { Documento, SolicitudPermiso } from '../api/tipos'
import { Boton } from '../componentes/Boton'
import { Campo } from '../componentes/Campo'
import { useContextoInterno } from '../componentes/contextoInterno'
import { Estado } from '../componentes/Estado'
import { Mensaje } from '../componentes/Mensaje'
import { useCarga } from '../componentes/useCarga'
import { useSesion } from '../contexto/useSesion'
import '../estilos/paneles.css'
import { formatearFechaHora, formatearTamanoArchivo } from '../utilidades/formato'
import { documentoDe, PREFIJO_VEHICULO, REQUISITOS, TAMANO_MAXIMO, type Requisito } from '../utilidades/requisitosRepartidor'

const TEXTO_ESTADO: Record<SolicitudPermiso['estado'], { texto: string; tono: 'exito' | 'aviso' | 'error' }> = {
  Pendiente: { texto: 'En revisión', tono: 'aviso' },
  Aprobada: { texto: 'Aprobada', tono: 'exito' },
  Aplicada: { texto: 'Aprobada', tono: 'exito' },
  Rechazada: { texto: 'Rechazada', tono: 'error' },
}

function TarjetaRequisito({
  requisito,
  documento,
  alCambiar,
}: {
  requisito: Requisito
  documento: Documento | undefined
  alCambiar: () => void
}) {
  const [trabajando, setTrabajando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function subir(archivo: File | undefined) {
    if (!archivo) return
    setError(null)
    if (archivo.size > TAMANO_MAXIMO) {
      setError('El archivo no puede pasar de 10 MB.')
      return
    }
    setTrabajando(true)
    try {
      if (documento) await eliminarDocumento(documento.id)
      await subirDocumento(archivo, `${requisito.nombre} - ${archivo.name}`)
      alCambiar()
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setTrabajando(false)
    }
  }

  return (
    <li className={`requisito${documento ? ' requisito--listo' : ''}`}>
      <div className="fila-titulo">
        <h3>{requisito.nombre}</h3>
        {documento ? <Estado tono="exito">Subido</Estado> : <Estado tono="neutro">Falta</Estado>}
      </div>
      <p className="tarjeta__apoyo">{requisito.ayuda}</p>
      {documento && (
        <p className="tarjeta__apoyo">
          {documento.nombre.slice(requisito.nombre.length + 3)} ({formatearTamanoArchivo(documento.tamanoBytes)})
        </p>
      )}
      <label className={`boton boton--secundario elegir-archivo${trabajando ? ' elegir-archivo--ocupado' : ''}`}>
        {documento ? 'Cambiar archivo' : 'Elegir archivo'}
        <span className="solo-lector"> de {requisito.nombre}</span>
        <input
          className="solo-lector"
          type="file"
          accept={requisito.acepta}
          disabled={trabajando}
          onChange={(evento) => {
            void subir(evento.target.files?.[0])
            evento.target.value = ''
          }}
        />
      </label>
      {trabajando && (
        <p role="status" className="tarjeta__apoyo">
          Subiendo...
        </p>
      )}
      <Mensaje tipo="error" texto={error} />
    </li>
  )
}

function FormularioVehiculo({ documento, alCambiar }: { documento: Documento | undefined; alCambiar: () => void }) {
  const [tipo, setTipo] = useState('Motor')
  const [marca, setMarca] = useState('')
  const [placa, setPlaca] = useState('')
  const [color, setColor] = useState('')
  const [editando, setEditando] = useState(false)
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const mostrarFormulario = !documento || editando

  async function guardar(evento: FormEvent) {
    evento.preventDefault()
    setError(null)
    const datos = [marca, placa, color].map((valor) => valor.trim())
    if (datos.some((valor) => valor === '')) {
      setError('Completa la marca y modelo, la placa y el color.')
      return
    }
    const [marcaLimpia, placaLimpia, colorLimpio] = datos
    const nombre = `${PREFIJO_VEHICULO}${tipo} ${marcaLimpia}, placa ${placaLimpia.toUpperCase()}, color ${colorLimpio}.txt`
    const contenido = `Tipo: ${tipo}\nMarca y modelo: ${marcaLimpia}\nPlaca: ${placaLimpia.toUpperCase()}\nColor: ${colorLimpio}\n`
    setGuardando(true)
    try {
      if (documento) await eliminarDocumento(documento.id)
      await subirDocumento(new File([contenido], nombre, { type: 'text/plain' }), nombre)
      setEditando(false)
      alCambiar()
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <li className={`requisito${documento ? ' requisito--listo' : ''}`}>
      <div className="fila-titulo">
        <h3>Tu vehículo</h3>
        {documento ? <Estado tono="exito">Registrado</Estado> : <Estado tono="neutro">Falta</Estado>}
      </div>
      {documento && !editando && (
        <>
          <p>{documento.nombre.slice(PREFIJO_VEHICULO.length).replace(/\.txt$/, '')}</p>
          <div className="acciones-fila">
            <Boton variante="texto" onClick={() => setEditando(true)}>
              Cambiar datos del vehículo
            </Boton>
          </div>
        </>
      )}
      {mostrarFormulario && (
        <form className="formulario" onSubmit={guardar} noValidate>
          <label className="selector">
            <span>Tipo de vehículo</span>
            <select value={tipo} onChange={(e) => setTipo(e.target.value)}>
              <option>Motor</option>
              <option>Carro</option>
              <option>Bicicleta</option>
            </select>
          </label>
          <Campo etiqueta="Marca y modelo" placeholder="Honda CG 150" value={marca} onChange={(e) => setMarca(e.target.value)} maxLength={60} />
          <Campo etiqueta="Placa" placeholder="K1234567" value={placa} onChange={(e) => setPlaca(e.target.value)} maxLength={15} />
          <Campo etiqueta="Color" placeholder="Rojo" value={color} onChange={(e) => setColor(e.target.value)} maxLength={30} />
          <Mensaje tipo="error" texto={error} />
          <div className="acciones-fila">
            <Boton type="submit" cargando={guardando}>
              Guardar vehículo
            </Boton>
            {editando && (
              <Boton variante="texto" onClick={() => setEditando(false)}>
                No cambiar
              </Boton>
            )}
          </div>
        </form>
      )}
    </li>
  )
}

export function SerRepartidor() {
  const { puedeRepartir, cargandoPermisos } = useContextoInterno()
  const { usuario } = useSesion()
  const cargarDocumentos = useCallback(() => listarDocumentos(), [])
  const cargarSolicitudes = useCallback(() => listarMisSolicitudes(), [])
  const documentos = useCarga(cargarDocumentos)
  const solicitudes = useCarga(cargarSolicitudes)
  const [enviando, setEnviando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [exito, setExito] = useState<string | null>(null)

  if (cargandoPermisos) {
    return (
      <p role="status" className="tarjeta__apoyo">
        Cargando...
      </p>
    )
  }

  if (puedeRepartir) {
    return (
      <>
        <h1>Ser repartidor</h1>
        <section className="pagina__vacia">
          <p>Ya eres repartidor. Puedes aceptar envíos desde Repartir.</p>
          <Link className="boton boton--principal" to="/repartir">
            Ir a Repartir
          </Link>
        </section>
      </>
    )
  }

  const lista = documentos.datos ?? []
  const vehiculo = lista.find((documento) => documento.nombre.startsWith(PREFIJO_VEHICULO))
  const faltan = REQUISITOS.filter((requisito) => !documentoDe(lista, requisito.nombre)).length + (vehiculo ? 0 : 1)
  const deRepartidor = (solicitudes.datos ?? []).filter((s) => s.permisoSolicitado === 'Repartidor')
  const pendiente = deRepartidor.some((s) => s.estado === 'Pendiente')

  async function enviar() {
    setError(null)
    setExito(null)
    setEnviando(true)
    try {
      await crearSolicitudPermiso('Repartidor')
      setExito('Enviamos tu solicitud. Un administrador revisará tus documentos y te avisaremos en Notificaciones.')
      solicitudes.recargar()
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <>
      <h1>Ser repartidor</h1>
      <p className="tarjeta__apoyo">
        Sube tus documentos y los datos de tu vehículo. Un administrador los revisa antes de darte el permiso para
        aceptar envíos.
      </p>

      <Mensaje tipo="error" texto={documentos.error ?? solicitudes.error} />

      {usuario && usuario.nombre === null && (
        <p className="tarjeta__apoyo">
          Tu cuenta todavía no tiene nombre. Agrégalo en <Link to="/cuenta">Mi cuenta</Link>: es lo que verán tus clientes.
        </p>
      )}

      {documentos.datos === null && !documentos.error ? (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      ) : (
        <section className="tarjeta" aria-labelledby="titulo-requisitos">
          <h2 id="titulo-requisitos">Lo que necesitamos</h2>
          <ul className="pasos-requisitos">
            {REQUISITOS.map((requisito) => (
              <TarjetaRequisito
                key={requisito.nombre}
                requisito={requisito}
                documento={documentoDe(lista, requisito.nombre)}
                alCambiar={documentos.recargar}
              />
            ))}
            <FormularioVehiculo documento={vehiculo} alCambiar={documentos.recargar} />
          </ul>
        </section>
      )}

      <section className="tarjeta" aria-labelledby="titulo-enviar-solicitud">
        <h2 id="titulo-enviar-solicitud">Enviar solicitud</h2>
        {pendiente ? (
          <p>Tu solicitud está en revisión. Te avisaremos en Notificaciones cuando un administrador la revise.</p>
        ) : faltan > 0 ? (
          <p className="tarjeta__apoyo">
            {faltan === 1 ? 'Falta 1 cosa' : `Faltan ${faltan} cosas`} de la lista para poder enviar la solicitud.
          </p>
        ) : (
          <p className="tarjeta__apoyo">Todo listo. Envía la solicitud para que la revisen.</p>
        )}
        <Mensaje tipo="error" texto={error} />
        <Mensaje tipo="exito" texto={exito} />
        {!pendiente && (
          <Boton variante="principal" cargando={enviando} disabled={faltan > 0} onClick={enviar}>
            Enviar solicitud
          </Boton>
        )}
      </section>

      {deRepartidor.length > 0 && (
        <section className="tarjeta" aria-labelledby="titulo-mis-solicitudes">
          <h2 id="titulo-mis-solicitudes">Tus solicitudes</h2>
          <ul className="archivos">
            {deRepartidor.map((solicitud) => (
              <li key={solicitud.id}>
                <span className="archivos__nombre">
                  {formatearFechaHora(solicitud.creadaEnUtc)}
                  {solicitud.motivoRechazo && ` · Motivo: ${solicitud.motivoRechazo}`}
                </span>
                <Estado tono={TEXTO_ESTADO[solicitud.estado].tono}>{TEXTO_ESTADO[solicitud.estado].texto}</Estado>
              </li>
            ))}
          </ul>
        </section>
      )}
    </>
  )
}
