const API_URL = process.env.NEXT_PUBLIC_API_URL || '';

export function trackInteraccion(
  entidadId: string,
  tipoEntidad: 'Servicio' | 'Atractivo',
  accion: string,
) {
  fetch(`${API_URL}/api/v1/telemetria/interaccion`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ entidadId, tipoEntidad, accion }),
  }).catch(() => {});
}
