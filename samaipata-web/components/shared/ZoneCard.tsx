'use client';

import { cn, EASE } from '@/lib/utils';
import { useOfflineBundle, type OfflineStatus } from '@/hooks/useOfflineBundle';
import {
  CloudDownload, CheckCircle2, Trash2, Loader2, AlertCircle,
  Mountain, Landmark, Building2, Grape
} from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';

// ── Config de zonas ──────────────────────────────────────
export interface ZoneConfig {
  id: string;
  nombre: string;
  descripcion: string;
  tamano: string;
  emoji: string;
  icono: React.ElementType;
  gradient: string;
  neonColor: string;
}

export const ZONES: ZoneConfig[] = [
  {
    id: 'fuerte', nombre: 'El Fuerte', descripcion: 'Sitio arqueológico Patrimonio UNESCO',
    tamano: '~4.2 MB', emoji: '🏛️', icono: Landmark,
    gradient: 'from-amber-500/20 to-orange-500/10', neonColor: 'var(--color-neon-amber)',
  },
  {
    id: 'centro', nombre: 'Centro', descripcion: 'Pueblo, servicios y gastronomía local',
    tamano: '~2.8 MB', emoji: '🏘️', icono: Building2,
    gradient: 'from-emerald-500/20 to-teal-500/10', neonColor: 'var(--color-neon-emerald)',
  },
  {
    id: 'cascadas', nombre: 'Cascadas', descripcion: 'Naranjal, Volcán y Bermejos',
    tamano: '~3.5 MB', emoji: '💧', icono: Mountain,
    gradient: 'from-blue-500/20 to-cyan-500/10', neonColor: 'var(--color-feedback-info)',
  },
  {
    id: 'higuera', nombre: 'La Higuera', descripcion: 'Ruta histórica del Che Guevara',
    tamano: '~1.9 MB', emoji: '🏔️', icono: Mountain,
    gradient: 'from-stone-500/20 to-zinc-500/10', neonColor: 'var(--color-samaipata-outline)',
  },
  {
    id: 'viñedos', nombre: 'Viñedos', descripcion: 'Bodegas y agroturismo',
    tamano: '~2.1 MB', emoji: '🍇', icono: Grape,
    gradient: 'from-purple-500/20 to-pink-500/10', neonColor: 'var(--color-neon-rose)',
  },
];

// ── Animaciones ────────────────────────────────────────────
const progressVariants = {
  initial: { width: '0%' },
  downloading: (progress: number) => ({
    width: `${progress}%`,
    transition: { duration: 0.4, ease: 'easeOut' }
  }),
  complete: {
    width: '100%',
    transition: { duration: 0.5, ease: EASE }
  }
};

const checkVariants = {
  hidden: { scale: 0, opacity: 0 },
  visible: {
    scale: 1,
    opacity: 1,
    transition: { type: 'spring', damping: 10, stiffness: 200 }
  }
};

const cardVariants = {
  hidden: { opacity: 0, y: 20, scale: 0.97 },
  visible: {
    opacity: 1, y: 0, scale: 1,
    transition: { duration: 0.5, ease: EASE }
  }
};

// ── Botón de descarga con progreso animado ────────────────
function DownloadButton({
  status,
  progress,
  neonColor,
  onDownload,
  onClear,
}: {
  status: OfflineStatus;
  progress: { fetched: number; total: number } | null;
  neonColor: string;
  onDownload: () => void;
  onClear: () => void;
}) {
  const percent = progress ? Math.round((progress.fetched / progress.total) * 100) : 0;

  if (status === 'downloading') {
    return (
      <div className="w-full rounded-2xl bg-stone-800/80 border border-stone-700/50 overflow-hidden">
        <div className="px-4 py-3 flex items-center gap-3">
          <Loader2 className="w-5 h-5 text-white animate-spin flex-shrink-0" />
          <div className="flex-1">
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-xs font-bold text-white">Descargando...</span>
              <span className="text-xs font-black text-white">{percent}%</span>
            </div>
            <div className="h-1.5 rounded-full bg-stone-700/50 overflow-hidden">
              <motion.div
                className="h-full rounded-full"
                style={{ backgroundColor: neonColor }}
                variants={progressVariants}
                initial="initial"
                animate="downloading"
                custom={percent}
              />
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (status === 'ready') {
    return (
      <div className="flex items-center gap-2 w-full">
        <div className="flex-1 flex items-center gap-2.5 px-4 py-3 rounded-2xl bg-[var(--color-neon-emerald)]/10 border border-[var(--color-neon-emerald)]/20">
          <motion.div variants={checkVariants} initial="hidden" animate="visible">
            <CheckCircle2 className="w-5 h-5 text-[var(--color-neon-emerald)]" />
          </motion.div>
          <span className="text-sm font-bold text-[var(--color-neon-emerald)]">Descargado</span>
        </div>
        <button
          onClick={onClear}
          className="p-3 rounded-2xl bg-red-500/10 border border-red-500/20 text-red-400 hover:bg-red-500/20 transition-colors"
          title="Borrar descarga"
        >
          <Trash2 className="w-4 h-4" />
        </button>
      </div>
    );
  }

  if (status === 'error') {
    return (
      <div className="flex flex-col gap-2 w-full">
        <div className="flex items-center gap-2 px-4 py-3 rounded-2xl bg-red-500/10 border border-red-500/20">
          <AlertCircle className="w-5 h-5 text-red-400 flex-shrink-0" />
          <span className="text-sm font-bold text-red-400">Error al descargar</span>
        </div>
        <button
          onClick={onDownload}
          className="w-full px-4 py-3 rounded-2xl bg-stone-800 border border-stone-700 text-sm font-bold text-stone-300 hover:bg-stone-700 transition-colors"
        >
          Reintentar
        </button>
      </div>
    );
  }

  // idle
  return (
    <button
      onClick={onDownload}
      className={cn(
        'w-full flex items-center justify-center gap-2.5 px-4 py-3.5 rounded-2xl',
        'bg-stone-800 border border-stone-700 text-white text-sm font-bold',
        'hover:bg-stone-700 hover:border-stone-600 active:scale-[0.98] transition-all',
        'shadow-lg shadow-black/20'
      )}
    >
      <CloudDownload className="w-5 h-5" />
      Descargar Zona
    </button>
  );
}

// ════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL
// ════════════════════════════════════════════════════════════
interface ZoneCardProps {
  zona: ZoneConfig;
  className?: string;
}

export function ZoneCard({ zona, className }: ZoneCardProps) {
  const { bundle, status, progress, download, clearCache } = useOfflineBundle(zona.id);
  const Icon = zona.icono;
  const isReady = status === 'ready';

  return (
    <motion.div
      variants={cardVariants}
      initial="hidden"
      animate="visible"
      whileHover={{
        y: -6,
        transition: { duration: 0.3, ease: EASE }
      }}
      className={cn('group', className)}
    >
      <div className={cn(
        'relative overflow-hidden rounded-3xl border transition-all duration-300',
        'bg-stone-900/80 backdrop-blur-sm',
        isReady
          ? `border-[${zona.neonColor}]/30 shadow-lg`
          : 'border-stone-800/60 hover:border-stone-700/60',
      )}
        style={isReady ? {
          borderColor: `${zona.neonColor}33`,
          boxShadow: `0 8px 32px ${zona.neonColor}15`
        } : undefined}
      >
        {/* Neon top border cuando está listo */}
        {isReady && (
          <motion.div
            initial={{ scaleX: 0 }}
            animate={{ scaleX: 1 }}
            className="absolute top-0 left-0 right-0 h-[2px]"
            style={{
              background: `linear-gradient(90deg, transparent, ${zona.neonColor}, transparent)`
            }}
          />
        )}

        {/* Decorative gradient */}
        <div className={cn(
          'absolute inset-0 bg-gradient-to-br opacity-30 transition-opacity duration-500',
          zona.gradient,
          isReady ? 'opacity-50' : 'group-hover:opacity-40'
        )} />

        {/* Badge estado */}
        <AnimatePresence>
          {isReady && (
            <motion.div
              initial={{ opacity: 0, scale: 0.5 }}
              animate={{ opacity: 1, scale: 1 }}
              exit={{ opacity: 0, scale: 0.5 }}
              transition={{ type: 'spring', damping: 15, stiffness: 300 }}
              className="absolute top-4 right-4 z-10"
            >
              <div
                className="text-white text-[9px] font-black uppercase px-2.5 py-1 rounded-full flex items-center gap-1"
                style={{
                  backgroundColor: `${zona.neonColor}22`,
                  border: `1px solid ${zona.neonColor}44`,
                  color: zona.neonColor,
                  boxShadow: `0 0 12px ${zona.neonColor}22`
                }}
              >
                <CheckCircle2 className="w-3 h-3" />
                Offline
              </div>
            </motion.div>
          )}
        </AnimatePresence>

        <div className="relative z-10 p-6">
          {/* Header */}
          <div className="flex items-start gap-4 mb-5">
            <div
              className="w-14 h-14 rounded-2xl flex items-center justify-center flex-shrink-0 border transition-colors"
              style={isReady ? {
                backgroundColor: `${zona.neonColor}15`,
                borderColor: `${zona.neonColor}30`,
              } : {
                backgroundColor: 'rgba(255,255,255,0.05)',
                borderColor: 'rgba(255,255,255,0.1)',
              }}
            >
              <Icon className="w-7 h-7" style={{ color: isReady ? zona.neonColor : '#a8a29e' }} />
            </div>

            <div className="flex-1 min-w-0">
              <h3 className="text-lg font-black text-white tracking-tight leading-tight">
                {zona.nombre}
              </h3>
              <p className="text-sm text-stone-400 font-medium mt-0.5 leading-snug">
                {zona.descripcion}
              </p>
            </div>
          </div>

          {/* Info de tamaño */}
          <div className="flex items-center justify-between mb-5">
            <span className="text-xs text-stone-500 font-bold uppercase tracking-wider">
              Tamaño estimado
            </span>
            <span className="text-sm font-black text-stone-300">
              {zona.tamano}
            </span>
          </div>

          {/* Contenido del bundle si está listo */}
          <AnimatePresence>
            {isReady && bundle && (
              <motion.div
                initial={{ opacity: 0, height: 0 }}
                animate={{ opacity: 1, height: 'auto' }}
                exit={{ opacity: 0, height: 0 }}
                className="flex items-center gap-3 mb-5 px-3 py-2.5 rounded-xl border"
                style={{
                  backgroundColor: `${zona.neonColor}08`,
                  borderColor: `${zona.neonColor}20`,
                }}
              >
                <span className="text-xs font-bold" style={{ color: zona.neonColor }}>
                  {bundle.atractivos.length} atractivos · {bundle.servicios.length} servicios
                </span>
                {bundle.alertas.length > 0 && (
                  <span className="text-[10px] font-black px-2 py-0.5 rounded-full bg-amber-500/15 text-amber-400 border border-amber-500/20">
                    {bundle.alertas.length} alerta{bundle.alertas.length > 1 ? 's' : ''}
                  </span>
                )}
              </motion.div>
            )}
          </AnimatePresence>

          {/* Botón de acción */}
          <DownloadButton
            status={status}
            progress={progress}
            neonColor={zona.neonColor}
            onDownload={download}
            onClear={clearCache}
          />
        </div>
      </div>
    </motion.div>
  );
}
