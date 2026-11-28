'use client';

import SafeImage from '@/components/ui/SafeImage';
import { MapPin, CloudRain, Check } from 'lucide-react';

interface IncidentePopupContentProps {
  tipo: string;
  nivel: number;
  mensaje: string | null;
  sector: string | null;
  progInicio: number | null;
  eventos: string[] | null;
  fotoUrl: string | null;
  clima: string | null;
  fecha: string | null;
  isManual?: boolean;
}

const NIVEL_CONFIG: Record<number, { label: string; bg: string; text: string; border: string }> = {
  1: { label: '🟢 Transitable', bg: 'bg-[hsl(var(--feedback-success-bg))]', text: 'text-[hsl(var(--feedback-success))]', border: 'border-[hsl(var(--feedback-success))]/30' },
  2: { label: '🟡 Precaución', bg: 'bg-[hsl(var(--feedback-warning-bg))]', text: 'text-[hsl(var(--feedback-warning))]', border: 'border-[hsl(var(--feedback-warning))]/30' },
  3: { label: '🔴 Cerrado', bg: 'bg-[hsl(var(--feedback-error-bg))]', text: 'text-[hsl(var(--feedback-error))]', border: 'border-[hsl(var(--feedback-error))]/30' },
};

const EVENTO_EMOJI: Record<string, string> = {
  DERRUMBE: '🪨',
  CAIDA_ROCAS: '🪨',
  CAIDA_DE_ROCAS: '🪨',
  INUNDACION: '🌊',
  FLUJO_BARRO: '🌊',
  FLUJO_DE_BARRO: '🌊',
  ACCIDENTE: '🚨',
  OBRA_VIAL: '🚧',
  DESLIZAMIENTO: '🏔️',
  VEGETACION: '🌿',
};

function getEventoEmoji(eventos: string[] | null): string {
  if (!eventos || eventos.length === 0) return '⚠️';
  const first = eventos[0].toUpperCase().replace(/ /g, '_');
  for (const [key, emoji] of Object.entries(EVENTO_EMOJI)) {
    if (first.includes(key)) return emoji;
  }
  return '⚠️';
}

function formatDate(fecha: string | null): string {
  if (!fecha) return '';
  try {
    return new Intl.DateTimeFormat('es-BO', {
      day: 'numeric',
      month: 'short',
      hour: '2-digit',
      minute: '2-digit',
    }).format(new Date(fecha));
  } catch {
    return fecha;
  }
}

export function IncidentePopupContent({
  tipo,
  nivel,
  mensaje,
  sector,
  progInicio,
  eventos,
  fotoUrl,
  clima,
  fecha,
  isManual,
}: IncidentePopupContentProps) {
  const nivelCfg = NIVEL_CONFIG[nivel] ?? NIVEL_CONFIG[1];
  const eventoEmoji = getEventoEmoji(eventos);

  return (
    <div className="w-full overflow-hidden rounded-xl bg-white/95 backdrop-blur-xl shadow-2xl">
      {fotoUrl && (
        <div className="relative w-full aspect-[4/3] overflow-hidden bg-stone-100">
          <SafeImage
            src={fotoUrl}
            alt={`Incidente: ${tipo}`}
            fill
            className="object-cover"
            sizes="288px"
          />
          <div className="absolute inset-0 bg-gradient-to-t from-black/60 via-transparent to-transparent" />
        </div>
      )}

      <div className="p-4 space-y-2.5">
        <div className="flex items-start gap-2.5">
          <span className="text-2xl mt-0.5">{eventoEmoji}</span>
          <div className="flex-1 min-w-0 space-y-1">
            <h3 className="font-display text-base font-black text-stone-900 dark:text-white uppercase leading-tight tracking-tight">
              {tipo}
            </h3>
            <div className="flex items-center gap-1.5 flex-wrap">
              <span className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-bold ${nivelCfg.bg} ${nivelCfg.text} border ${nivelCfg.border}`}>
                {nivelCfg.label}
              </span>
              {isManual && (
                <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700 text-[10px] font-bold border border-emerald-200">
                  <Check className="w-3 h-3" /> Verificado
                </span>
              )}
            </div>
          </div>
        </div>

        {fecha && (
          <p className="text-[11px] font-sans text-stone-400 dark:text-white/40 tracking-normal">
            {formatDate(fecha)}
          </p>
        )}

        {sector && (
          <div className="flex items-center gap-1.5">
            <MapPin className="w-3 h-3 text-stone-400 shrink-0" />
            <span className="text-xs font-sans text-stone-600 dark:text-white/60 truncate tracking-normal">
              {sector}
              {progInicio != null && (
                <span className="ml-1 font-mono text-stone-400 dark:text-white/40">
                  Km {progInicio.toFixed(1)}
                </span>
              )}
            </span>
          </div>
        )}

        {clima && (
          <div className="flex items-center gap-1.5">
            <CloudRain className="w-3 h-3 text-blue-400 shrink-0" />
            <span className="text-xs font-sans text-stone-600 dark:text-white/60 truncate tracking-normal">{clima}</span>
          </div>
        )}

        {eventos && eventos.length > 0 && (
          <div className="flex flex-wrap gap-1">
            {eventos.slice(0, 3).map((e, i) => (
              <span key={i} className="inline-flex items-center gap-1 px-2 py-0.5 bg-stone-100 dark:bg-white/5 rounded text-[10px] font-medium text-stone-500 dark:text-white/50">
                {getEventoEmoji([e])} {e}
              </span>
            ))}
          </div>
        )}

        {mensaje && (
          <div className="bg-stone-50 dark:bg-white/5 rounded-lg p-3 border border-stone-200 dark:border-white/10">
            <p className="text-xs font-sans text-stone-600 dark:text-white/70 leading-relaxed tracking-normal">
              {mensaje}
            </p>
          </div>
        )}
      </div>
    </div>
  );
}
