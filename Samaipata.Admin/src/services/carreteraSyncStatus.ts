import { getBaseUrl } from '../lib/api/config';

/**
 * Real state of the background ABC sync, as reported by
 * `GET /api/v1/carretera/abc/sync-status` (RoadAdmin policy).
 * The API keeps it in memory: everything is null until the first attempt after startup.
 */
export interface AbcSyncStatus {
  available: boolean;
  lastAttemptUtc: string | null;
  lastSuccessUtc: string | null;
  lastError: string | null;
  consecutiveFailures: number;
  nextAttemptUtc: string | null;
}

/** Value of `actualizadoPor` written by the background ABC sync. */
export const ABC_SYNC_AUTHOR = 'ABC-Sync';

/** Value of `actualizadoPor` written by a manual edit without a known user. */
const MANUAL_AUTHOR = 'Manual';

function isAbcSyncStatus(value: unknown): value is AbcSyncStatus {
  if (!value || typeof value !== 'object') return false;
  const v = value as Record<string, unknown>;
  return typeof v.available === 'boolean' && typeof v.consecutiveFailures === 'number';
}

/**
 * Uses plain fetch (like the road data hook) instead of the axios client, so polling
 * neither toggles the global loading indicator nor triggers the 401 logout redirect.
 * Any non-2xx response, network error or unexpected body throws; callers treat that
 * as "status unavailable" (e.g. an older API without this endpoint).
 */
export async function fetchAbcSyncStatus(): Promise<AbcSyncStatus> {
  const response = await fetch(`${getBaseUrl()}/v1/carretera/abc/sync-status`, {
    credentials: 'include',
  });
  if (!response.ok) throw new Error(`HTTP ${response.status}`);
  const body: unknown = await response.json();
  if (!isAbcSyncStatus(body)) throw new Error('Unexpected sync-status response');
  return body;
}

/** Formats an API date the same way as the rest of the road page. */
export function formatSyncDate(value: string | null | undefined): string | null {
  if (!value) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date.toLocaleString('es-BO');
}

/**
 * Describes who wrote the current road data, based on `actualizadoPor`:
 * the ABC sync, a manual edit (optionally by a named user), or unknown (old/test data).
 */
export function describeUpdateSource(actualizadoPor: string | null | undefined): string {
  if (!actualizadoPor) return '(origen desconocido)';
  if (actualizadoPor === ABC_SYNC_AUTHOR) return '(automática, ABC)';
  if (actualizadoPor === MANUAL_AUTHOR) return '(manual)';
  return `(manual, por ${actualizadoPor})`;
}
