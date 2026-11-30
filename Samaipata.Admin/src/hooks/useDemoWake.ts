import { useEffect, useState } from 'react';
import { isDemoBuild, pingApi } from '../lib/demoWake';

const ESTIMATED_SECONDS = 60;
const POLL_INTERVAL_MS = 3_000;
const MAX_WAIT_MS = 120_000;

export interface DemoWakeState {
  /** True while the demo API has not answered yet (always false outside demo builds). */
  waking: boolean;
  /** Estimated seconds until the API is up, counting down to 0. */
  secondsLeft: number;
}

/**
 * Demo builds only: polls the API health endpoint every few seconds until it answers or
 * MAX_WAIT_MS elapses (then sign-in is allowed anyway and a real error shows if it is still down).
 */
export function useDemoWake(): DemoWakeState {
  const [waking, setWaking] = useState(isDemoBuild);
  const [secondsLeft, setSecondsLeft] = useState(ESTIMATED_SECONDS);

  useEffect(() => {
    if (!isDemoBuild) return;

    let cancelled = false;
    let pollTimer: ReturnType<typeof setTimeout> | undefined;
    const startedAt = Date.now();

    const countdown = setInterval(() => {
      setSecondsLeft((s) => Math.max(0, s - 1));
    }, 1_000);

    const stop = () => {
      clearInterval(countdown);
      if (!cancelled) setWaking(false);
    };

    // One request in flight at a time: the next poll is scheduled after the previous one settles.
    const poll = async () => {
      const awake = await pingApi();
      if (cancelled) return;
      if (awake || Date.now() - startedAt >= MAX_WAIT_MS) {
        stop();
        return;
      }
      pollTimer = setTimeout(poll, POLL_INTERVAL_MS);
    };
    void poll();

    return () => {
      cancelled = true;
      clearInterval(countdown);
      if (pollTimer) clearTimeout(pollTimer);
    };
  }, []);

  return { waking, secondsLeft };
}
