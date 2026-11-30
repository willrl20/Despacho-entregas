import { useEffect, useState } from 'react'
import { mensajeDeError } from '../../api/cliente'
import { descargarDocumento } from '../../api/documentos'
import type { Documento } from '../../api/tipos'
import { Boton } from '../../componentes/Boton'
import { Mensaje } from '../../componentes/Mensaje'
import { formatearTamanoArchivo } from '../../utilidades/formato'

// Los documentos piden la sesión, así que se descargan con el token y se muestran desde la memoria del navegador.
export function VistaDocumento({ documento }: { documento: Documento }) {
  const [url, setUrl] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    return () => {
      if (url) URL.revokeObjectURL(url)
    }
  }, [url])

  async function ver() {
    setError(null)
    setCargando(true)
    try {
      const archivo = await descargarDocumento(documento)
      setUrl(URL.createObjectURL(archivo.contenido))
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    } finally {
      setCargando(false)
    }
  }

  const esImagen = documento.tipoContenido.startsWith('image/')

  return (
    <li>
      <span className="archivos__nombre">
        {documento.nombre} ({formatearTamanoArchivo(documento.tamanoBytes)})
      </span>
      {url === null ? (
        <Boton variante="texto" cargando={cargando} onClick={ver}>
          Ver
        </Boton>
      ) : (
        <a className="boton boton--texto" href={url} target="_blank" rel="noopener noreferrer" download={esImagen ? undefined : documento.nombre}>
          {esImagen ? 'Abrir en grande' : 'Abrir archivo'}
        </a>
      )}
      {url && esImagen && <img className="archivos__vista" src={url} alt={documento.nombre} />}
      <Mensaje tipo="error" texto={error} />
    </li>
  )
}
