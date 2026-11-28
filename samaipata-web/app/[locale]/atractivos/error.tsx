'use client';

import { useEffect } from 'react';
import { logger } from '@/lib/logger';
import { AlertTriangle, MapPin } from 'lucide-react';
import Link from 'next/link';

export default function AtractivosError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    logger.error('[Atractivos Error]', error);
  }, [error]);

  return (
    <div className="min-h-[60vh] flex flex-col items-center justify-center p-8 bg-stone-50 rounded-t-3xl border-t border-stone-200/50 mt-10 text-center">
      <div className="w-16 h-16 bg-amber-50 rounded-2xl flex items-center justify-center mb-6 border border-amber-100 rotate-3">
        <AlertTriangle className="w-8 h-8 text-amber-500" />
      </div>
      
      <h2 className="text-2xl font-bold text-stone-800 mb-3">No pudimos cargar los atractivos</h2>
      
      <p className="text-stone-600 max-w-md mb-8 leading-relaxed">
        Tuvimos un inconveniente al conectar con el servidor para traerte la lista de lugares turísticos.
      </p>
      
      <div className="flex flex-col sm:flex-row gap-4">
        <button
          onClick={() => reset()}
          className="px-6 py-2.5 bg-stone-800 text-white rounded-full font-medium hover:bg-stone-900 transition-colors"
        >
          Volver a Intentar
        </button>
        <Link 
          href="/"
          className="px-6 py-2.5 bg-white text-stone-700 border border-stone-300 rounded-full font-medium hover:bg-stone-50 transition-colors flex items-center justify-center gap-2"
        >
          <MapPin size={18} />
          Ir al Inicio
        </Link>
      </div>
    </div>
  );
}
