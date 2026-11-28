'use client';

import { useEffect } from 'react';
import { logger } from '@/lib/logger';
import { Map, RotateCcw } from 'lucide-react';
import { Link } from '@/src/i18n/navigation';

export default function MapaError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    logger.error('[Mapa Error]', error);
  }, [error]);

  return (
    <div className="min-h-screen bg-black flex items-center justify-center px-6">
      <div className="text-center max-w-md">
        <div className="w-20 h-20 bg-emerald-500/10 rounded-3xl flex items-center justify-center mx-auto mb-6">
          <Map className="w-10 h-10 text-emerald-400 opacity-60" />
        </div>
        <h2 className="text-3xl font-black text-white mb-3">Mapa no disponible</h2>
        <p className="text-stone-400 mb-8">
          No pudimos cargar el mapa interactivo. Verifica tu conexión o intenta recargar.
        </p>
        <div className="flex flex-col sm:flex-row gap-4 justify-center">
          <button
            onClick={reset}
            className="px-6 py-3 bg-emerald-500 hover:bg-emerald-400 text-black font-bold rounded-full text-xs uppercase tracking-widest transition-colors flex items-center gap-2"
          >
            <RotateCcw className="w-4 h-4" />
            Reintentar
          </button>
          <Link
            href="/"
            className="px-6 py-3 border border-white/20 text-white/60 rounded-full text-xs font-bold uppercase tracking-widest hover:bg-white/10 transition-colors"
          >
            Volver al inicio
          </Link>
        </div>
      </div>
    </div>
  );
}
