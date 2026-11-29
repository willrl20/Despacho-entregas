import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { MarcoInterno } from './componentes/MarcoInterno'
import { RutaProtegida } from './componentes/RutaProtegida'
import { ProveedorSesion } from './contexto/ProveedorSesion'
import { Activar } from './paginas/Activar'
import { AuditoriaAdmin } from './paginas/administracion/AuditoriaAdmin'
import { CorreosAdmin } from './paginas/administracion/CorreosAdmin'
import { PestanasAdministracion } from './paginas/administracion/PestanasAdministracion'
import { ReportesAdmin } from './paginas/administracion/ReportesAdmin'
import { SolicitudesAdmin } from './paginas/administracion/SolicitudesAdmin'
import { UsuariosAdmin } from './paginas/administracion/UsuariosAdmin'
import { CrearEnvio } from './paginas/CrearEnvio'
import { DetalleEnvio } from './paginas/DetalleEnvio'
import { IniciarSesion } from './paginas/IniciarSesion'
import { MiCuenta } from './paginas/MiCuenta'
import { MisEnvios } from './paginas/MisEnvios'
import { NoExiste } from './paginas/NoExiste'
import { Notificaciones } from './paginas/Notificaciones'
import { Recuperar } from './paginas/Recuperar'
import { Registro } from './paginas/Registro'
import { Repartir } from './paginas/Repartir'
import { SerRepartidor } from './paginas/SerRepartidor'
import { DetalleEntrega } from './paginas/repartir/DetalleEntrega'
import { Disponibles } from './paginas/repartir/Disponibles'
import { MisEntregas } from './paginas/repartir/MisEntregas'
import { PestanasRepartir } from './paginas/repartir/PestanasRepartir'

export default function App() {
  return (
    <BrowserRouter>
      <ProveedorSesion>
        <Routes>
          <Route path="/iniciar-sesion" element={<IniciarSesion />} />
          <Route path="/registro" element={<Registro />} />
          <Route path="/recuperar" element={<Recuperar />} />
          <Route path="/activar" element={<Activar />} />
          <Route element={<RutaProtegida />}>
            <Route element={<MarcoInterno />}>
              <Route index element={<MisEnvios />} />
              <Route path="envios/nuevo" element={<CrearEnvio />} />
              <Route path="envios/:id" element={<DetalleEnvio />} />
              <Route path="repartir" element={<Repartir />}>
                <Route element={<PestanasRepartir />}>
                  <Route index element={<Disponibles />} />
                  <Route path="mis-entregas" element={<MisEntregas />} />
                </Route>
                <Route path="entregas/:id" element={<DetalleEntrega />} />
              </Route>
              <Route path="ser-repartidor" element={<SerRepartidor />} />
              <Route path="notificaciones" element={<Notificaciones />} />
              <Route path="cuenta" element={<MiCuenta />} />
              <Route path="administracion" element={<PestanasAdministracion />}>
                <Route index element={<SolicitudesAdmin />} />
                <Route path="usuarios" element={<UsuariosAdmin />} />
                <Route path="reportes" element={<ReportesAdmin />} />
                <Route path="correos" element={<CorreosAdmin />} />
                <Route path="auditoria" element={<AuditoriaAdmin />} />
              </Route>
            </Route>
          </Route>
          <Route path="*" element={<NoExiste />} />
        </Routes>
      </ProveedorSesion>
    </BrowserRouter>
  )
}
