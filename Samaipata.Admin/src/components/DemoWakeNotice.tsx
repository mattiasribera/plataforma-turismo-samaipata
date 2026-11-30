import { Loader2 } from 'lucide-react';
import { useDemoWake } from '../hooks/useDemoWake';

/** Demo builds only: the "waking the API" notice with its estimated countdown. */
export function DemoWakeNotice() {
  const { waking, notify, secondsLeft } = useDemoWake();
  if (!waking || !notify) return null;

  return (
    <div
      role="status"
      aria-live="polite"
      className="mb-6 p-4 bg-amber-500/10 border border-amber-500/20 rounded-2xl flex items-start gap-3 text-amber-100 text-sm"
    >
      <Loader2 className="w-5 h-5 flex-shrink-0 text-amber-400 animate-spin" aria-hidden="true" />
      <div>
        <p className="font-semibold">Despertando la demo…</p>
        <p>El servidor gratuito se apaga cuando nadie lo usa y tarda hasta un minuto en arrancar.</p>
        <p className="mt-1 text-amber-200/80">
          {secondsLeft > 0 ? `Tiempo estimado: ${secondsLeft} s` : 'Ya casi está…'}
        </p>
      </div>
    </div>
  );
}
