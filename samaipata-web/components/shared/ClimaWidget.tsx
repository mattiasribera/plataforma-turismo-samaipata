'use client';

import { useClima, getEmojiForCondicion } from '@/hooks/useClima';
import { cn } from '@/lib/utils';
import { CloudOff } from 'lucide-react';

interface ClimaWidgetProps {
  className?: string;
  compact?: boolean;
}

export function ClimaWidget({ className, compact = false }: ClimaWidgetProps) {
  const { clima, loading, error } = useClima();

  if (loading) {
    return (
      <div className={cn('flex items-center gap-2 px-3 py-1.5', className)}>
        <div className="w-4 h-4 rounded-full bg-stone-200 dark:bg-stone-700 animate-pulse" />
        <div className="w-12 h-3 rounded bg-stone-200 dark:bg-stone-700 animate-pulse" />
      </div>
    );
  }

  if (error || !clima) {
    return (
      <div className={cn('flex items-center gap-1.5 text-stone-400', className)}>
        <CloudOff className="w-3.5 h-3.5" />
        {!compact && <span className="text-[10px] font-bold">Clima</span>}
      </div>
    );
  }

  const emoji = getEmojiForCondicion(clima.condicion);
  const lluvia = clima.probabilidadLluvia > 0;

  if (compact) {
    return (
      <div className={cn(
        'flex items-center gap-1.5 text-sm font-bold',
        'text-stone-700 dark:text-stone-300',
        className,
      )}>
        <span className="text-base leading-none">{emoji}</span>
        <span>{Math.round(clima.temperatura)}°</span>
      </div>
    );
  }

  return (
    <div className={cn(
      'flex items-center gap-2 px-3 py-1.5 rounded-full',
      'bg-white/60 dark:bg-stone-800/60 backdrop-blur-sm',
      'border border-stone-200/50 dark:border-stone-700/50',
      'text-xs',
      className,
    )}>
      <span className="text-base leading-none">{emoji}</span>

      <div className="flex items-baseline gap-1">
        <span className="font-black text-stone-900 dark:text-stone-100 text-sm">
          {Math.round(clima.temperatura)}°C
        </span>
      </div>

      <span className="text-stone-400 dark:text-stone-500">|</span>

      <span className="font-medium text-stone-600 dark:text-stone-400 truncate max-w-[100px]">
        {clima.condicion}
      </span>

      {lluvia && (
        <span className="text-[9px] font-black px-1.5 py-0.5 rounded-full bg-blue-100 dark:bg-blue-900/40 text-blue-700 dark:text-blue-300">
          💧 {Math.round(clima.probabilidadLluvia)}%
        </span>
      )}
    </div>
  );
}
