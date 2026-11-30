'use client';

import { useEffect } from 'react';

/** Cheap anonymous endpoint, reached through the same-origin /api rewrite (no CORS). */
export const DEMO_WAKE_URL = '/api/health';

// One ping per page load, however many times the layout mounts (locale switches, StrictMode).
let pinged = false;

/**
 * Demo builds only (NEXT_PUBLIC_DEMO_MODE=true): fires one fire-and-forget request so the
 * free-plan API, which sleeps when idle, starts booting while the visitor reads the page.
 * Renders nothing and never reports errors.
 */
export function DemoWakePing() {
  useEffect(() => {
    if (process.env.NEXT_PUBLIC_DEMO_MODE !== 'true' || pinged) return;
    pinged = true;
    fetch(DEMO_WAKE_URL, { cache: 'no-store', keepalive: true }).catch(() => {});
  }, []);

  return null;
}
