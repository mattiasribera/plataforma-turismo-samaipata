/**
 * Logger condicional — solo imprime en desarrollo.
 * En produccion los mensajes se suprimen (no se filtran a la consola del browser).
 */

const isDev = process.env.NODE_ENV === 'development';

export const logger = {
  log: (...args: unknown[]) => { if (isDev) console.log('[DEV]', ...args); },
  warn: (...args: unknown[]) => { if (isDev) console.warn('[DEV]', ...args); },
  error: (...args: unknown[]) => { if (isDev) console.error('[DEV]', ...args); },
  info: (...args: unknown[]) => { if (isDev) console.info('[DEV]', ...args); },
};
