import type { MetodoPago } from '../api/tipos'
import { formatearPrecio } from './formato'

export function nombreMetodoPago(metodo: MetodoPago): string {
  return metodo === 'Tarjeta' ? 'Tarjeta' : 'Efectivo'
}

// El pago se hace siempre al entregar el paquete (pago contra entrega), sea el cliente quien envía o quien recibe.
export function momentoDeCobro(): 'entrega' {
  return 'entrega'
}

export function textoCobro(metodo: MetodoPago, costo: number): string {
  const como = metodo === 'Tarjeta' ? 'con tarjeta en el datáfono' : 'en efectivo'
  return `Cobra ${formatearPrecio(costo)} ${como} al entregar el paquete.`
}

export function textoPagoCliente(metodo: MetodoPago): string {
  return metodo === 'Tarjeta'
    ? 'Se paga con tarjeta en el datáfono del repartidor cuando entregue el paquete.'
    : 'Se paga en efectivo al repartidor cuando entregue el paquete.'
}
