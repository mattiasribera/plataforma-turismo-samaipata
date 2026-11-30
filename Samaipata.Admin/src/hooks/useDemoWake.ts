import { useEffect, useSyncExternalStore } from 'react';
import { getDemoWakeSnapshot, subscribeDemoWake, wakeDemoApi, type DemoWakeSnapshot } from '../lib/demoWake';

/**
 * Reads the shared demo wake-up state (see lib/demoWake). Subscribers share one watcher and one
 * countdown; unmounting only unsubscribes. Outside demo builds it is static: waking stays false.
 */
export function useDemoWake(): DemoWakeSnapshot {
  useEffect(() => {
    // main.tsx already starts it on load; idempotent, kept so the hook works on its own.
    wakeDemoApi();
  }, []);

  return useSyncExternalStore(subscribeDemoWake, getDemoWakeSnapshot);
}
