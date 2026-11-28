'use client';

import { useEffect } from 'react';
import { logger } from '@/lib/logger';
import { AlertCircle, RefreshCcw } from 'lucide-react';

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    // Registra el error en el lado del cliente (o envíalo a un servicio de telemetría si existe)
    logger.error('[Global Error Boundary]', error);
  }, [error]);

  return (
    <div className="min-h-screen bg-stone-50 flex items-center justify-center p-4 relative overflow-hidden">
      
      <div className="relative z-10 max-w-lg w-full bg-white/60 backdrop-blur-xl border border-stone-200/50 rounded-3xl p-8 md:p-12 text-center shadow-2xl">
        <div className="w-20 h-20 bg-red-50 rounded-full flex items-center justify-center mx-auto mb-6 border border-red-100">
          <AlertCircle className="w-10 h-10 text-red-500" />
        </div>
        
        <h1 className="text-3xl font-display font-black text-stone-900 mb-4">
          Algo no salió como esperábamos
        </h1>
        
        <p className="text-stone-600 mb-8 leading-relaxed">
          Hemos detectado un problema técnico inesperado en el portal. 
          Puedes intentar recargar la página para ver si el problema se ha resuelto.
        </p>
        
        <button
          onClick={() => reset()}
          className="inline-flex items-center gap-2 bg-emerald-600 hover:bg-emerald-700 text-white font-medium px-6 py-3 rounded-full transition-all hover:scale-105 hover:shadow-lg active:scale-95"
        >
          <RefreshCcw className="w-5 h-5" />
          Intentar Nuevamente
        </button>
      </div>
    </div>
  );
}
