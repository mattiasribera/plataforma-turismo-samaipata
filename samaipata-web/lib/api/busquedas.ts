const API_URL = process.env.NEXT_PUBLIC_API_URL || '';

/** Reports a finished search (result selected, Enter, or a zero-result search left alone) to the API. */
export function logBusqueda(termino: string, resultadosCount: number) {
  fetch(`${API_URL}/api/buscar/log`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ termino, resultadosCount }),
  }).catch(() => {});
}
