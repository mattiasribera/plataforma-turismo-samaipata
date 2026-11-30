/**
 * Demo-only wake-up for the free-plan API, which sleeps when idle and takes up to a minute to boot.
 * Enabled only when the build sets VITE_DEMO_MODE=true (the public demo's vercel.json does).
 */
export const isDemoBuild = import.meta.env.VITE_DEMO_MODE === 'true';

/** Cheap anonymous endpoint, reached through the same-origin /api rewrite (no CORS). */
export const DEMO_WAKE_URL = '/api/health';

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

/** Fire-and-forget ping on first load, so the API starts booting before the visitor needs it. */
export function wakeDemoApi(): void {
  if (isDemoBuild) void pingApi();
}
