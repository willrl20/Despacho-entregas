import type { TamanoPaquete } from '../../api/tipos'
import { CajaTamano } from '../../componentes/CajaTamano'
import { Campo } from '../../componentes/Campo'
import { nombreTamano } from '../../utilidades/formato'
import type { FormularioEnvio } from './formulario'

interface PropiedadesPasoPaquete {
  formulario: FormularioEnvio
  cambiar: (cambios: Partial<FormularioEnvio>) => void
}

const TAMANOS: TamanoPaquete[] = ['Pequeno', 'Mediano', 'Grande']

export function PasoPaquete({ formulario, cambiar }: PropiedadesPasoPaquete) {
  const recibe = formulario.modalidad !== 'Recibir'

  return (
    <>
      <Campo
        etiqueta="¿Qué vas a enviar?"
        name="descripcion"
        maxLength={200}
        required
        placeholder="Documentos"
        value={formulario.descripcion}
        onChange={(evento) => cambiar({ descripcion: evento.target.value })}
      />

      <fieldset className="grupo">
        <legend>Tamaño del paquete</legend>
        <div className="cajas">
          {TAMANOS.map((tamano) => (
            <label key={tamano} className="opcion opcion--caja">
              <input
                type="radio"
                name="tamano"
                value={tamano}
                checked={formulario.tamano === tamano}
                onChange={() => cambiar({ tamano })}
              />
              <CajaTamano tamano={tamano} />
              <span>{nombreTamano(tamano)}</span>
            </label>
          ))}
        </div>
      </fieldset>

      <Campo
        etiqueta={recibe ? 'Nombre de quien recibe el paquete' : 'Nombre de quien lo entrega'}
        name="contactoNombre"
        autoComplete="name"
        maxLength={100}
        required
        value={formulario.contactoNombre}
        onChange={(evento) => cambiar({ contactoNombre: evento.target.value })}
      />
      <Campo
        etiqueta="Teléfono de contacto"
        type="tel"
        name="contactoTelefono"
        autoComplete="tel"
        inputMode="tel"
        maxLength={20}
        required
        placeholder="809-555-1234"
        value={formulario.contactoTelefono}
        onChange={(evento) => cambiar({ contactoTelefono: evento.target.value })}
      />
    </>
  )
}
