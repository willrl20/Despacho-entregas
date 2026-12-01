export interface DatosVehiculo {
  descripcion: string
  placa: string | null
  color: string | null
}

// El vehículo llega como "Motor Honda CG 150, placa K1234567, color Rojo" (así lo guarda Ser repartidor).
export function separarVehiculo(texto: string): DatosVehiculo {
  const partes = /^(.+?), placa (.+?), color (.+)$/.exec(texto)
  if (!partes) return { descripcion: texto, placa: null, color: null }
  return { descripcion: partes[1], placa: partes[2], color: partes[3] }
}
