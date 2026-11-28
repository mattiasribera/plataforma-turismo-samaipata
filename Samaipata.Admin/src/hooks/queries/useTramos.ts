import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getBaseUrl } from '../../lib/api/config';

const API_URL = getBaseUrl();
const TRAMOS_KEY = ['rutaTramos'] as const;

/** Road segment as returned by `GET /v1/ruta-rn7`. Coordinates are `[lat, lng]` pairs. */
export interface RutaTramo {
  id: string;
  zonaId: string;
  label: string;
  orden: number;
  coordenadasJson: string;
  version: number;
  createdAt?: string;
  updatedAt?: string | null;
  updatedBy?: string | null;
}

/** Body of `PUT /v1/ruta-rn7/{zonaId}`. `version` is the version the edit started from (0 = new). */
export interface RutaTramoSave {
  zonaId: string;
  label: string;
  orden: number;
  coordenadas: [number, number][];
  version: number;
}

export const CONFLICT_MESSAGE = 'Otra persona modificó este tramo. Recargue para ver la última versión.';

/** Error of a single segment save, keeping the HTTP status so the editor can react to 409/400. */
export class TramoSaveError extends Error {
  readonly status: number;
  readonly currentVersion?: number;

  constructor(message: string, status: number, currentVersion?: number) {
    super(message);
    this.name = 'TramoSaveError';
    this.status = status;
    this.currentVersion = currentVersion;
  }
}

/** Parses a `coordenadasJson` string (`[[lat, lng], ...]`). Returns `[]` when it is not valid. */
function parseCoords(json: string): [number, number][] {
  try {
    const parsed: unknown = JSON.parse(json);
    return Array.isArray(parsed) ? (parsed as [number, number][]) : [];
  } catch {
    return [];
  }
}

async function fetchTramos(): Promise<RutaTramo[]> {
  const res = await fetch(`${API_URL}/v1/ruta-rn7`, { credentials: 'include' });
  if (!res.ok) throw new Error('Error al cargar tramos');
  return res.json();
}

/** Extracts a readable message from a 400 body (plain text or ProblemDetails). */
function describeBadRequest(body: string): string {
  try {
    const parsed: unknown = JSON.parse(body);
    if (typeof parsed === 'string') return parsed;
    if (parsed && typeof parsed === 'object') {
      const problem = parsed as { title?: string; detail?: string; errors?: Record<string, string[]> };
      const fieldErrors = problem.errors ? Object.values(problem.errors).flat() : [];
      if (fieldErrors.length > 0) return fieldErrors.join(' ');
      return problem.detail ?? problem.title ?? body;
    }
  } catch {
    // Plain-text body.
  }
  return body;
}

async function saveTramo(tramo: RutaTramoSave): Promise<RutaTramo> {
  const { zonaId, ...body } = tramo;
  const res = await fetch(`${API_URL}/v1/ruta-rn7/${encodeURIComponent(zonaId)}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(body),
  });

  if (res.ok) return res.json();

  const text = await res.text();
  if (res.status === 409) {
    let currentVersion: number | undefined;
    try {
      currentVersion = (JSON.parse(text) as { currentVersion?: number }).currentVersion;
    } catch {
      // No body details.
    }
    throw new TramoSaveError(CONFLICT_MESSAGE, 409, currentVersion);
  }
  if (res.status === 400) {
    throw new TramoSaveError(`El servidor rechazó el tramo: ${describeBadRequest(text)}`, 400);
  }
  throw new TramoSaveError(text || `Error HTTP ${res.status} al guardar el tramo`, res.status);
}

export function useTramos() {
  return useQuery<RutaTramo[]>({
    queryKey: TRAMOS_KEY,
    queryFn: fetchTramos,
    staleTime: 60_000,
  });
}

/** Saves one segment with optimistic concurrency and patches the cached list with the result. */
export function useSaveTramo() {
  const qc = useQueryClient();
  return useMutation<RutaTramo, TramoSaveError, RutaTramoSave>({
    mutationFn: saveTramo,
    onSuccess: (saved) => {
      qc.setQueryData<RutaTramo[]>(TRAMOS_KEY, (prev) => {
        if (!prev) return [saved];
        const exists = prev.some((t) => t.zonaId === saved.zonaId);
        return exists ? prev.map((t) => (t.zonaId === saved.zonaId ? saved : t)) : [...prev, saved];
      });
    },
  });
}

export { parseCoords };
