'use client';

import { useEffect } from 'react';
import { logger } from '@/lib/logger';
import { Coffee, RotateCcw } from 'lucide-react';
import { Link } from '@/src/i18n/navigation';

export default function ServiciosError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    logger.error('[Servicios Error]', error);
  }, [error]);

  return (
    <div className="min-h-[50vh] flex flex-col items-center justify-center p-8 bg-white/50 backdrop-blur-sm rounded-3xl border border-stone-200 mt-10 text-center mx-4 max-w-3xl md:mx-auto shadow-sm">
      <div className="w-16 h-16 bg-stone-100 rounded-full flex items-center justify-center mb-6 text-stone-400">
        <Coffee className="w-8 h-8 opacity-50" />
      </div>
      
      <h2 className="text-2xl font-bold text-stone-800 mb-3">Los servicios no están disponibles</h2>
      
      <p className="text-stone-500 max-w-md mb-8">
        No logramos cargar la lista de hospedajes o restaurantes en este momento. Inténtalo más tarde.
      </p>
      
      <div className="flex flex-col sm:flex-row gap-4">
        <button
          onClick={() => reset()}
          className="px-6 py-2 border border-emerald-600 text-emerald-700 rounded-lg hover:bg-emerald-50 transition-colors flex items-center justify-center gap-2"
        >
          <RotateCcw size={18} />
          Refrescar Lista
        </button>
        <Link 
          href="/"
          className="px-6 py-2 bg-stone-100 text-stone-600 rounded-lg hover:bg-stone-200 transition-colors"
        >
          Volver a la portada
        </Link>
      </div>
    </div>
  );
}
