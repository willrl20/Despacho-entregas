import { Link } from 'react-router-dom'

export function TarjetaPermisoRepartidor() {
  return (
    <section className="tarjeta" aria-labelledby="titulo-permiso-repartidor">
      <h2 id="titulo-permiso-repartidor">Trabaja como repartidor</h2>
      <p className="tarjeta__apoyo">
        Sube tus documentos y los datos de tu vehículo. Un administrador los revisa y te da el permiso para aceptar
        envíos.
      </p>
      <Link className="boton boton--secundario" to="/ser-repartidor">
        Quiero ser repartidor
      </Link>
    </section>
  )
}
