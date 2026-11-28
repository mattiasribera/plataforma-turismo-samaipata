interface TramoInfo {
  id: string;
  label: string;
  descripcion: string;
  kmEstimados: number;
  minutosEstimados: number;
  velocidadPromedio: string;
}

export const TRAMO_INFO: Record<string, TramoInfo> = {
  "sc-la-guardia": {
    id: "sc-la-guardia",
    label: "Santa Cruz → La Guardia",
    descripcion: "Doble vía plana, inicio de ruta",
    kmEstimados: 12,
    minutosEstimados: 12,
    velocidadPromedio: "55 km/h",
  },
  "la-guardia-el-torno": {
    id: "la-guardia-el-torno",
    label: "La Guardia → El Torno",
    descripcion: "Carretera asfaltada, zona agrícola",
    kmEstimados: 35,
    minutosEstimados: 38,
    velocidadPromedio: "55 km/h",
  },
  "el-torno-angostura": {
    id: "el-torno-angostura",
    label: "El Torno → La Angostura",
    descripcion: "Inicio de montaña, curvas sinuosas",
    kmEstimados: 73,
    minutosEstimados: 109,
    velocidadPromedio: "40 km/h",
  },
  "angostura-bermejo": {
    id: "angostura-bermejo",
    label: "La Angostura → Bermejo",
    descripcion: "Zona crítica de derrumbes",
    kmEstimados: 9,
    minutosEstimados: 20,
    velocidadPromedio: "25 km/h",
  },
  "bermejo-cuevas": {
    id: "bermejo-cuevas",
    label: "Bermejo → Las Cuevas",
    descripcion: "Altitud máxima, neblina frecuente",
    kmEstimados: 12,
    minutosEstimados: 35,
    velocidadPromedio: "20 km/h",
  },
  "cuevas-samaipata": {
    id: "cuevas-samaipata",
    label: "Las Cuevas → Samaipata",
    descripcion: "Bajada final al pueblo",
    kmEstimados: 13,
    minutosEstimados: 25,
    velocidadPromedio: "30 km/h",
  },
};

export const TRAMO_ORDER = [
  "sc-la-guardia",
  "la-guardia-el-torno",
  "el-torno-angostura",
  "angostura-bermejo",
  "bermejo-cuevas",
  "cuevas-samaipata",
] as const;

export function calcularETA(
  tramosStatus: Record<string, number> | null
): {
  estado: 'abierto' | 'precaucion' | 'cerrado';
  kmTotal: number;
  minutosEstimados: number;
  label: string;
  bloqueo?: { tramo: string; zona: string };
  detalles: Array<{ tramoId: string; label: string; minutosBase: number; minutosReales: number; nivel: number; ajustado: boolean }>;
} {
  const detalles: Array<{ tramoId: string; label: string; minutosBase: number; minutosReales: number; nivel: number; ajustado: boolean }> = [];
  let minutosTotal = 0;
  let tienePrecaucion = false;
  for (const tramoId of TRAMO_ORDER) {
    const info = TRAMO_INFO[tramoId];
    if (!info) continue;
    const nivel = tramosStatus?.[tramoId] ?? 1;
    const minutosBase = info.minutosEstimados;
    let minutosReales = minutosBase;
    let ajustado = false;
    if (nivel === 3) {
      return { estado: 'cerrado' as const, kmTotal: 0, minutosEstimados: 0, label: '⛔ Ruta Bloqueada', bloqueo: { tramo: tramoId, zona: info.label }, detalles };
    }
    if (nivel === 2) {
      minutosReales = minutosBase * 2;
      ajustado = true;
      tienePrecaucion = true;
    }
    minutosTotal += minutosReales;
    detalles.push({ tramoId, label: info.label, minutosBase, minutosReales, nivel, ajustado });
  }
  const horas = Math.floor(minutosTotal / 60);
  const mins = minutosTotal % 60;
  const label = horas > 0 ? `~${horas}h ${mins > 0 ? mins + 'min' : ''}` : `~${mins}min`;
  return {
    estado: tienePrecaucion ? 'precaucion' as const : 'abierto' as const,
    kmTotal: 153,
    minutosEstimados: minutosTotal,
    label,
    detalles,
  };
}
