import type { MetodoPago } from '../api/tipos'
import { formatearPrecio } from './formato'

export function nombreMetodoPago(metodo: MetodoPago): string {
  return metodo === 'Tarjeta' ? 'Tarjeta' : 'Efectivo'
}

// El cliente paga donde está él: si envía, cuando le recogen el paquete; si recibe, cuando se lo entregan.
export function momentoDeCobro(modalidad: string): 'recogida' | 'entrega' {
  return modalidad === 'Recibir' ? 'entrega' : 'recogida'
}

export function textoCobro(metodo: MetodoPago, modalidad: string, costo: number): string {
  const cuando = momentoDeCobro(modalidad) === 'recogida' ? 'al recoger el paquete' : 'al entregar el paquete'
  const como = metodo === 'Tarjeta' ? 'con tarjeta en el datáfono' : 'en efectivo'
  return `Cobra ${formatearPrecio(costo)} ${como} ${cuando}.`
}

export function textoPagoCliente(metodo: MetodoPago, modalidad: string): string {
  const cuando = momentoDeCobro(modalidad) === 'recogida' ? 'cuando recoja el paquete' : 'cuando te lo entregue'
  return metodo === 'Tarjeta'
    ? `Pagas con tarjeta en el datáfono del repartidor, ${cuando}.`
    : `Pagas en efectivo al repartidor, ${cuando}.`
}
