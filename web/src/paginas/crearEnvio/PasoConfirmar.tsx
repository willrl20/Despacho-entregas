import type { Cotizacion } from '../../api/tipos'
import { describirDetalleDireccion } from '../../utilidades/direccion'
import { formatearDistancia, formatearMinutos, formatearPrecio, nombreTamano } from '../../utilidades/formato'
import type { FormularioEnvio } from './formulario'

interface PropiedadesPasoConfirmar {
  formulario: FormularioEnvio
  cotizacion: Cotizacion | null
  calculando: boolean
}

export function PasoConfirmar({ formulario, cotizacion, calculando }: PropiedadesPasoConfirmar) {
  const recibe = formulario.modalidad !== 'Recibir'
  const detalleOrigen = describirDetalleDireccion({
    tipoLugar: formulario.origenTipoLugar ?? 'Otro',
    edificio: formulario.origenEdificio.trim() || null,
    piso: formulario.origenPiso.trim() || null,
    apartamento: formulario.origenApartamento.trim() || null,
    indicaciones: formulario.origenIndicaciones.trim() || null,
  })
  const detalleDestino = describirDetalleDireccion({
    tipoLugar: formulario.destinoTipoLugar ?? 'Otro',
    edificio: formulario.destinoEdificio.trim() || null,
    piso: formulario.destinoPiso.trim() || null,
    apartamento: formulario.destinoApartamento.trim() || null,
    indicaciones: formulario.destinoIndicaciones.trim() || null,
  })

  return (
    <>
      {calculando && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {cotizacion && (
        <div className="precio">
          <div className="precio__dato">
            <span className="precio__etiqueta">Distancia</span>
            <span className="precio__cifra">{formatearDistancia(cotizacion.distanciaKm)}</span>
          </div>
          <div className="precio__dato">
            <span className="precio__etiqueta">Precio</span>
            <span className="precio__cifra precio__cifra--principal">{formatearPrecio(cotizacion.costo)}</span>
          </div>
        </div>
      )}

      {cotizacion && (
        <p className="precio__tiempo">Viaje estimado: {formatearMinutos(cotizacion.minutosEstimados)}</p>
      )}

      <dl className="detalle__datos">
        <dt>Tipo</dt>
        <dd>{formulario.modalidad === 'Recibir' ? 'Recibir: me traen algo a mí' : 'Enviar: yo entrego un paquete'}</dd>
        <dt>Recogida</dt>
        <dd>
          {detalleOrigen}
          {formulario.origenReferencia.trim() && (
            <>
              <br />
              Referencia: {formulario.origenReferencia.trim()}
            </>
          )}
        </dd>
        <dt>Entrega</dt>
        <dd>
          {detalleDestino}
          {formulario.destinoReferencia.trim() && (
            <>
              <br />
              Referencia: {formulario.destinoReferencia.trim()}
            </>
          )}
        </dd>
        <dt>Paquete</dt>
        <dd>{formulario.descripcion.trim()}</dd>
        <dt>Tamaño</dt>
        <dd>{formulario.tamano ? nombreTamano(formulario.tamano) : ''}</dd>
        <dt>{recibe ? 'Recibe' : 'Entrega'}</dt>
        <dd>
          {formulario.contactoNombre.trim()} · {formulario.contactoTelefono.trim()}
        </dd>
      </dl>
    </>
  )
}
