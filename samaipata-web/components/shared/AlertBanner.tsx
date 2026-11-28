'use client';

import { useAlertasPolling, type AlertaLocal } from '@/hooks/useAlertasPolling';
import { X, Info, AlertCircle, Siren } from 'lucide-react';
import { useState, useEffect } from 'react';
import { cn } from '@/lib/utils';

// ── Configuración de severidad ─────────────────────────────────
function getSeveridadConfig(severidad: number) {
  switch (severidad) {
    case 2: // Crítica
      return {
        bg: 'bg-red-600',
        text: 'text-white',
        icon: Siren,
        iconClass: 'text-white animate-pulse',
        cerrable: false,
        label: 'CRÍTICA',
      };
    case 1: // Advertencia
      return {
        bg: 'bg-amber-500',
        text: 'text-amber-950',
        icon: AlertCircle,
        iconClass: 'text-amber-900',
        cerrable: true,
        label: 'ADVERTENCIA',
      };
    default: // Info
      return {
        bg: 'bg-blue-500',
        text: 'text-white',
        icon: Info,
        iconClass: 'text-blue-100',
        cerrable: true,
        label: 'INFO',
      };
  }
}

// ── Emoji por tipo ─────────────────────────────────────────────
function getTipoEmoji(tipoValor: number): string {
  const emojis = ['🛣️', '🌧️', '🎉', '🔧', '🚨', '📌'];
  return emojis[tipoValor] || '📌';
}

// ── Componente individual de alerta ────────────────────────────
function AlertaItem({ alerta, onCerrar }: { alerta: AlertaLocal; onCerrar: (id: string) => void }) {
  const config = getSeveridadConfig(alerta.severidadValor);
  const Icono = config.icon;

  return (
    <div className={cn(
      'flex items-start gap-3 px-4 py-3 transition-all duration-300',
      config.bg,
    )}>
      <Icono className={cn('h-5 w-5 flex-shrink-0 mt-0.5', config.iconClass)} />

      <div className="flex-1 min-w-0">
        <div className="flex items-center gap-2 flex-wrap">
          <span className={cn(
            'text-[10px] font-black px-1.5 py-0.5 rounded uppercase tracking-wider',
            alerta.severidadValor === 2 ? 'bg-white/20 text-white' :
            alerta.severidadValor === 1 ? 'bg-amber-900/20 text-amber-900' :
            'bg-white/20 text-white'
          )}>
            {config.label}
          </span>
          <span className="text-sm">{getTipoEmoji(alerta.tipoValor)}</span>
        </div>

        <p className={cn('text-sm font-bold mt-1', config.text)}>
          {alerta.titulo}
        </p>
        <p className={cn(
          'text-xs mt-0.5',
          alerta.severidadValor === 2 ? 'text-red-100' :
          alerta.severidadValor === 1 ? 'text-amber-800' :
          'text-blue-100'
        )}>
          {alerta.descripcion}
        </p>

        {alerta.zonaAfectada && (
          <p className={cn(
            'text-[10px] mt-1',
            alerta.severidadValor === 2 ? 'text-red-200' :
            alerta.severidadValor === 1 ? 'text-amber-700' :
            'text-blue-200'
          )}>
            📍 {alerta.zonaAfectada}
          </p>
        )}
      </div>

      {config.cerrable && (
        <button
          onClick={() => onCerrar(alerta.id)}
          className={cn(
            'p-1 rounded-lg transition-colors flex-shrink-0',
            alerta.severidadValor === 1 ? 'hover:bg-amber-600/30 text-amber-900' : 'hover:bg-white/20 text-white'
          )}
          aria-label="Cerrar alerta"
        >
          <X className="h-4 w-4" />
        </button>
      )}
    </div>
  );
}

// ════════════════════════════════════════════════════════════════
// BANNER PRINCIPAL
// ════════════════════════════════════════════════════════════════
export function AlertBanner() {
  const { alertas, isLoading: loading } = useAlertasPolling();
  const [cerradas, setCerradas] = useState<Set<string>>(new Set());

  // Reabrir alertas de advertencia/info cada 10 minutos
  useEffect(() => {
    const interval = setInterval(() => {
      setCerradas(new Set());
    }, 10 * 60 * 1000);
    return () => clearInterval(interval);
  }, []);

  const handleCerrar = (id: string) => {
    setCerradas(prev => {
      const next = new Set(prev);
      next.add(id);
      return next;
    });
  };

  // Filtrar alertas visibles
  const alertasVisibles = (alertas ?? []).filter(a => {
    if (cerradas.has(a.id)) return false;
    return true;
  });

  // Las críticas van primero
  const alertasOrdenadas = [...alertasVisibles].sort((a, b) => b.severidadValor - a.severidadValor);

  if (loading || alertasOrdenadas.length === 0) return null;

  return (
    <div style={{ top: 'var(--sai-top, 0px)' }} className="sticky z-[95]">
      {alertasOrdenadas.map(alerta => (
        <AlertaItem key={alerta.id} alerta={alerta} onCerrar={handleCerrar} />
      ))}
    </div>
  );
}
