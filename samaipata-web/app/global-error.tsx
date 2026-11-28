'use client';

import { useEffect } from 'react';
import { logger } from '@/lib/logger';

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    logger.error('Global error caught:', error);
  }, [error]);

  return (
    <html>
      <body>
        <div className="min-h-screen flex items-center justify-center bg-black text-white px-6">
          <div className="text-center max-w-md">
            <h1 className="text-6xl font-black text-emerald-400 mb-4">500</h1>
            <h2 className="text-2xl font-bold mb-2">Error del servidor</h2>
            <p className="text-stone-400 mb-8">
              Algo salió mal inesperadamente. Intenta recargar la página.
            </p>
            <button
              onClick={reset}
              className="px-8 py-3 bg-emerald-500 hover:bg-emerald-400 text-black font-bold rounded-full text-sm uppercase tracking-widest transition-colors"
            >
              Reintentar
            </button>
          </div>
        </div>
      </body>
    </html>
  );
}
