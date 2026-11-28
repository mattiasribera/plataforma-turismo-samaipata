'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { AlertTriangle, X, MapPin, RefreshCw, Wifi, WifiOff } from 'lucide-react';
import { cn } from '@/lib/utils';
import { useCarreteraSummary } from '@/hooks/useCarreteraSummary';

function getNivelInfo(nivel: number | undefined) {
  switch (nivel) {
    case 1: return {
      emoji: '🟢',
      titulo: 'Ruta Abierta',
      bgColor: 'bg-[hsl(var(--feedback-success-bg))]',
      borderColor: 'border-[hsl(var(--feedback-success))]/50',
      textColor: 'text-[hsl(var(--feedback-success))]',
      iconColor: 'text-[hsl(var(--feedback-success))]',
    };
    case 2: return {
      emoji: '🟡',
      titulo: 'Precaución en la Ruta',
      bgColor: 'bg-[hsl(var(--feedback-warning-bg))]',
      borderColor: 'border-[hsl(var(--feedback-warning))]/50',
      textColor: 'text-[hsl(var(--feedback-warning))]',
      iconColor: 'text-[hsl(var(--feedback-warning))]',
    };
    case 3: return {
      emoji: '🔴',
      titulo: 'CARRETERA CERRADA',
      bgColor: 'bg-[hsl(var(--feedback-error-bg))]',
      borderColor: 'border-[hsl(var(--feedback-error))]/70',
      textColor: 'text-[hsl(var(--feedback-error))]',
      iconColor: 'text-[hsl(var(--feedback-error))] animate-pulse',
    };
    default: return null;
  }
}

export function CarreteraAlertBanner() {
  const { summary, loading, error } = useCarreteraSummary();
  const [visible, setVisible] = useState(true);

  useEffect(() => {
    if (summary && summary.nivelAlerta >= 2) {
      setVisible(true);
    }
  }, [summary]);

  if (!visible) return null;

  if (loading && !summary) {
    return (
      <div style={{ top: 'var(--sai-top, 0px)' }} className="sticky z-[95] border-b-2 border-[hsl(var(--feedback-success))]/20 bg-[hsl(var(--feedback-success-bg))]">
        <div className="max-w-7xl mx-auto px-3 py-2 sm:px-4">
          <div className="flex items-center gap-2">
            <RefreshCw className="w-4 h-4 text-[hsl(var(--feedback-success))] animate-spin" />
            <p className="text-xs text-stone-500">Cargando estado de la carretera...</p>
          </div>
        </div>
      </div>
    );
  }

  if (!summary || summary.nivelAlerta < 1) return null;

  const info = getNivelInfo(summary.nivelAlerta);
  if (!info) return null;

  return (
    <div style={{ top: 'var(--sai-top, 0px)' }} className={cn("sticky z-[95] border-b-2", info.bgColor, info.borderColor)}>
      <div className="max-w-7xl mx-auto px-3 py-2 sm:px-4">
        <div className="flex items-center justify-between gap-3">
          <div className="flex items-center gap-2 sm:gap-3 flex-1 min-w-0">
            <AlertTriangle className={cn("w-4 h-4 sm:w-5 sm:h-5 flex-shrink-0", info.iconColor)} />
            <div className="flex items-center gap-2 min-w-0">
              <span className="text-lg sm:text-xl flex-shrink-0">{info.emoji}</span>
              <div className="min-w-0">
                <p className={cn("text-xs sm:text-sm font-bold truncate", info.textColor)}>
                  {info.titulo}
                </p>
                {summary.reason && (
                  <p className="text-xs text-stone-600 dark:text-stone-300 truncate hidden sm:block">
                    {summary.reason}
                  </p>
                )}
              </div>
            </div>
          </div>

          <div className="flex items-center gap-2 flex-shrink-0">
            {summary.isManual && (
              <span className="hidden sm:inline-flex items-center gap-1 text-[10px] font-black uppercase tracking-widest text-[hsl(var(--feedback-warning))]">
                ⚠️ Actualización manual
              </span>
            )}
            {error && (
              <span className="hidden sm:inline-flex items-center gap-1 text-[10px] text-stone-400">
                <WifiOff className="w-3 h-3" /> Sin conexión
              </span>
            )}
            {!error && (
              <span className="hidden sm:inline-flex items-center gap-1 text-[10px] text-stone-400">
                <Wifi className="w-3 h-3" /> En vivo
              </span>
            )}
            <Link
              href="/mapa?mode=carretera"
              className={cn(
                "flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-medium transition-colors",
                info.bgColor,
                "hover:bg-white/10"
              )}
            >
              <MapPin className="w-3.5 h-3.5" />
              <span className="hidden sm:inline">Ver</span>
            </Link>
            <button
              onClick={() => setVisible(false)}
              className="p-1.5 rounded-lg hover:bg-black/10 dark:hover:bg-white/10 transition-colors text-stone-400"
              aria-label="Cerrar alerta"
            >
              <X className="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>

      {summary.lastUpdate && (
        <div className="px-3 pb-1 sm:px-4">
          <p className="text-[9px] text-stone-400 dark:text-white/20">
            Actualizado: {new Date(summary.lastUpdate).toLocaleString('es-BO', {
              dateStyle: 'short',
              timeStyle: 'short',
            })}
            {summary.actualizadoPor && summary.actualizadoPor !== 'ABC' && (
              <span className="ml-1">· {summary.actualizadoPor}</span>
            )}
          </p>
        </div>
      )}
    </div>
  );
}
