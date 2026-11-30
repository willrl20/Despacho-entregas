import { useCallback, useState } from 'react'
import { cambiarRol, desactivarUsuario, forzarRestablecimiento, listarUsuarios, reactivarUsuario } from '../../api/administracion'
import { mensajeDeError } from '../../api/cliente'
import type { RespuestaMensaje, UsuarioListado } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { Campo } from '../../componentes/Campo'
import { DialogoConfirmar } from '../../componentes/DialogoConfirmar'
import { Estado } from '../../componentes/Estado'
import { Mensaje } from '../../componentes/Mensaje'
import { useCarga } from '../../componentes/useCarga'
import { useSesion } from '../../contexto/useSesion'

interface Accion {
  titulo: string
  texto: string
  boton: string
  ejecutar: () => Promise<RespuestaMensaje>
}

function estadoDe(usuario: UsuarioListado) {
  if (usuario.desactivado) return <Estado tono="error">Desactivado</Estado>
  if (!usuario.activada) return <Estado tono="aviso">Sin activar</Estado>
  return <Estado tono="exito">Activo</Estado>
}

export function UsuariosAdmin() {
  const { usuario: yo } = useSesion()
  const cargar = useCallback(() => listarUsuarios(), [])
  const { datos, error, recargar } = useCarga(cargar)
  const [buscar, setBuscar] = useState('')
  const [accion, setAccion] = useState<Accion | null>(null)
  const [procesando, setProcesando] = useState(false)
  const [resultado, setResultado] = useState<{ tipo: 'exito' | 'error'; texto: string } | null>(null)

  async function confirmar() {
    if (!accion) return
    setProcesando(true)
    try {
      const respuesta = await accion.ejecutar()
      setResultado({ tipo: 'exito', texto: respuesta.mensaje })
      recargar()
    } catch (fallo) {
      setResultado({ tipo: 'error', texto: mensajeDeError(fallo) })
    } finally {
      setProcesando(false)
      setAccion(null)
    }
  }

  function preguntar(nueva: Accion) {
    setResultado(null)
    setAccion(nueva)
  }

  const filtro = buscar.trim().toLowerCase()
  const lista = (datos ?? []).filter((u) => u.correo.toLowerCase().includes(filtro))

  return (
    <>
      <Campo etiqueta="Buscar por correo" type="search" value={buscar} onChange={(e) => setBuscar(e.target.value)} />

      {resultado && <Mensaje tipo={resultado.tipo} texto={resultado.texto} />}
      <Mensaje tipo="error" texto={error} />

      {datos === null && !error && (
        <p role="status" className="tarjeta__apoyo">
          Cargando...
        </p>
      )}

      {datos && lista.length === 0 && <p className="tarjeta__apoyo">Ningún usuario coincide con la búsqueda.</p>}

      <ul className="lista-tarjetas lista-tarjetas--doble">
        {lista.map((usuario) => {
          const soyYo = usuario.id === yo?.id
          const esAdmin = usuario.rol === 'Administrador'
          return (
            <li key={usuario.id}>
              <div className="fila-titulo">
                <h2>{usuario.correo}</h2>
                {estadoDe(usuario)}
              </div>
              <dl className="datos-cortos">
                <dt>Tipo</dt>
                <dd>{esAdmin ? 'Administrador' : 'Estándar'}</dd>
                <dt>Número</dt>
                <dd>{usuario.id}</dd>
              </dl>
              {soyYo ? (
                <p className="tarjeta__apoyo">Esta es tu cuenta.</p>
              ) : (
                <div className="acciones-fila">
                  <Boton
                    variante="texto"
                    onClick={() =>
                      preguntar({
                        titulo: esAdmin ? '¿Quitar el permiso de administrador?' : '¿Hacer administrador?',
                        texto: esAdmin
                          ? `${usuario.correo} pasará a ser un usuario Estándar.`
                          : `${usuario.correo} podrá revisar solicitudes, usuarios y reportes.`,
                        boton: esAdmin ? 'Quitar administrador' : 'Hacer administrador',
                        ejecutar: () => cambiarRol(usuario.id, esAdmin ? 'Estandar' : 'Administrador'),
                      })
                    }
                  >
                    {esAdmin ? 'Quitar administrador' : 'Hacer administrador'}
                  </Boton>
                  {usuario.desactivado ? (
                    <Boton
                      variante="texto"
                      onClick={() =>
                        preguntar({
                          titulo: '¿Reactivar la cuenta?',
                          texto: `${usuario.correo} podrá volver a iniciar sesión.`,
                          boton: 'Reactivar',
                          ejecutar: () => reactivarUsuario(usuario.id),
                        })
                      }
                    >
                      Reactivar
                    </Boton>
                  ) : (
                    <Boton
                      variante="texto"
                      onClick={() =>
                        preguntar({
                          titulo: '¿Desactivar la cuenta?',
                          texto: `${usuario.correo} no podrá iniciar sesión y se cerrarán sus sesiones abiertas. Puedes reactivarla después.`,
                          boton: 'Desactivar',
                          ejecutar: () => desactivarUsuario(usuario.id),
                        })
                      }
                    >
                      Desactivar
                    </Boton>
                  )}
                  {usuario.activada && !usuario.desactivado && (
                    <Boton
                      variante="texto"
                      onClick={() =>
                        preguntar({
                          titulo: '¿Pedir que cambie la contraseña?',
                          texto: `Le enviaremos a ${usuario.correo} un código para que ponga una contraseña nueva.`,
                          boton: 'Enviar código',
                          ejecutar: () => forzarRestablecimiento(usuario.id),
                        })
                      }
                    >
                      Enviar código de contraseña
                    </Boton>
                  )}
                </div>
              )}
            </li>
          )
        })}
      </ul>

      <DialogoConfirmar
        abierto={accion !== null}
        titulo={accion?.titulo ?? ''}
        texto={accion?.texto ?? ''}
        textoConfirmar={accion?.boton ?? ''}
        textoConservar="Volver"
        cargando={procesando}
        alConfirmar={confirmar}
        alCerrar={() => setAccion(null)}
        confirmarPrincipal
      />
    </>
  )
}
