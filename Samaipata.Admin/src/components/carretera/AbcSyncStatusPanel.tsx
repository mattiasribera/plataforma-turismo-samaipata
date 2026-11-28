import { useQuery } from '@tanstack/react-query';
import { AlertTriangle, CheckCircle, HelpCircle, Loader2 } from 'lucide-react';
import { fetchAbcSyncStatus, formatSyncDate, type AbcSyncStatus } from '../../services/carreteraSyncStatus';

const ABC_FULL_NAME = 'Administradora Boliviana de Carreteras';

/** Matches the road data polling interval so both blocks stay in step. */
const SYNC_STATUS_REFRESH_MS = 30_000;

function useAbcSyncStatus() {
  return useQuery<AbcSyncStatus>({
    queryKey: ['carreteraAbcSyncStatus'],
    queryFn: fetchAbcSyncStatus,
    staleTime: SYNC_STATUS_REFRESH_MS,
    refetchInterval: SYNC_STATUS_REFRESH_MS,
    // An API without this endpoint answers 404 on every call; retrying only adds noise.
    retry: false,
  });
}

const NEUTRAL_BOX = 'bg-slate-900/50 border-slate-700 text-slate-400';

/**
 * Shows the real state of the automatic ABC sync. It never blocks the page:
 * while loading, before the first attempt, or when the endpoint is unavailable,
 * it shows a neutral message instead.
 */
export function AbcSyncStatusPanel() {
  const { data: status, isLoading, isError } = useAbcSyncStatus();

  if (isLoading) {
    return (
      <div className={`flex items-center gap-2 px-4 py-3 rounded-lg border text-xs ${NEUTRAL_BOX}`}>
        <Loader2 className="w-4 h-4 animate-spin" />
        Consultando la sincronización con la ABC…
      </div>
    );
  }

  if (isError || !status) {
    return (
      <div className={`flex items-center gap-2 px-4 py-3 rounded-lg border text-xs ${NEUTRAL_BOX}`}>
        <HelpCircle className="w-4 h-4" />
        Estado de sincronización no disponible
      </div>
    );
  }

  if (status.available) {
    const lastSuccess = formatSyncDate(status.lastSuccessUtc);
    return (
      <div
        title={ABC_FULL_NAME}
        className="flex items-start gap-2 px-4 py-3 rounded-lg border text-xs bg-emerald-500/10 border-emerald-500/30 text-emerald-300"
      >
        <CheckCircle className="w-4 h-4 mt-0.5 flex-shrink-0" />
        <div>
          <p className="font-bold text-emerald-400">Sincronizado con la ABC</p>
          {lastSuccess && <p className="mt-0.5">Última sincronización exitosa: {lastSuccess}</p>}
        </div>
      </div>
    );
  }

  if (!status.lastAttemptUtc) {
    return (
      <div className={`flex items-center gap-2 px-4 py-3 rounded-lg border text-xs ${NEUTRAL_BOX}`}>
        <Loader2 className="w-4 h-4 animate-spin" />
        Comprobando la sincronización con la ABC…
      </div>
    );
  }

  const lastSuccess = formatSyncDate(status.lastSuccessUtc) ?? 'ninguna desde que se inició el sistema';
  const nextAttempt = formatSyncDate(status.nextAttemptUtc);
  return (
    <div
      role="status"
      title={ABC_FULL_NAME}
      className="flex items-start gap-2 px-4 py-3 rounded-lg border text-xs bg-amber-500/10 border-amber-500/40 text-amber-200"
    >
      <AlertTriangle className="w-4 h-4 mt-0.5 flex-shrink-0 text-amber-400" />
      <div className="space-y-0.5">
        <p className="font-bold text-amber-400">
          La sincronización automática con la ABC no está funcionando
        </p>
        {status.lastError && <p>Motivo: {status.lastError}</p>}
        <p>Última sincronización exitosa: {lastSuccess}</p>
        {nextAttempt && <p>Próximo intento: {nextAttempt}</p>}
        <p className="pt-1 text-amber-300">Mientras tanto, actualice el estado manualmente.</p>
      </div>
    </div>
  );
}
