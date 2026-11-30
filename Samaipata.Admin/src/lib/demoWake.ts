/**
 * Demo-only wake-up for the free-plan API, which sleeps when idle and takes up to a minute to boot.
 * Enabled only when the build sets VITE_DEMO_MODE=true (the public demo's vercel.json does).
 *
 * One shared watcher per page load: it pings on startup, polls until the API answers, and keeps
 * a single countdown that every subscriber (app-shell loading state, login page) reads.
 */
export const isDemoBuild = import.meta.env.VITE_DEMO_MODE === 'true';

/** Cheap anonymous endpoint, reached through the same-origin /api rewrite (no CORS). */
export const DEMO_WAKE_URL = '/api/health';

const ESTIMATED_SECONDS = 60;
const POLL_INTERVAL_MS = 3_000;
const MAX_WAIT_MS = 120_000;
/** A warm API answers well before this, so the notice never flashes on a normal load. */
const NOTIFY_DELAY_MS = 1_500;

export interface DemoWakeSnapshot {
  /** True while the demo API has not answered yet (always false outside demo builds). */
  waking: boolean;
  /** True once waking has lasted longer than NOTIFY_DELAY_MS: time to show the notice. */
  notify: boolean;
  /** Estimated seconds until the API is up, counting down to 0. */
  secondsLeft: number;
}

let snapshot: DemoWakeSnapshot = { waking: isDemoBuild, notify: false, secondsLeft: ESTIMATED_SECONDS };
const listeners = new Set<() => void>();
let started = false;

function update(patch: Partial<DemoWakeSnapshot>): void {
  snapshot = { ...snapshot, ...patch };
  listeners.forEach((listener) => listener());
}

export function subscribeDemoWake(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function getDemoWakeSnapshot(): DemoWakeSnapshot {
  return snapshot;
}

/** Resolves true when the API answered with a success status; never rejects. */
export async function pingApi(timeoutMs = 10_000): Promise<boolean> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const response = await fetch(DEMO_WAKE_URL, { cache: 'no-store', signal: controller.signal });
    return response.ok;
  } catch {
    return false;
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Starts the shared watcher once (no-op outside demo builds): pings immediately, then every
 * POLL_INTERVAL_MS until the API answers or MAX_WAIT_MS elapses. Then sign-in is allowed anyway
 * and a real connection error shows if the API is still down. All timers stop when it ends.
 */
export function wakeDemoApi(): void {
  if (!isDemoBuild || started) return;
  started = true;

  const startedAt = Date.now();
  let pollTimer: ReturnType<typeof setTimeout> | undefined;
  const notifyTimer = setTimeout(() => update({ notify: true }), NOTIFY_DELAY_MS);
  const countdown = setInterval(() => {
    update({ secondsLeft: Math.max(0, snapshot.secondsLeft - 1) });
  }, 1_000);

  const finish = () => {
    clearTimeout(notifyTimer);
    clearInterval(countdown);
    if (pollTimer) clearTimeout(pollTimer);
    update({ waking: false, notify: false });
  };

  // One request in flight at a time: the next poll is scheduled after the previous one settles.
  const poll = async () => {
    const awake = await pingApi();
    if (awake || Date.now() - startedAt >= MAX_WAIT_MS) {
      finish();
      return;
    }
    pollTimer = setTimeout(poll, POLL_INTERVAL_MS);
  };
  void poll();
}
