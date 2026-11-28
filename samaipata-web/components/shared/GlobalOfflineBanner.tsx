'use client';

import { MapPin, X, Compass } from 'lucide-react';
import { cn, EASE } from '@/lib/utils';
import { useOfflineContext } from '@/components/providers/OfflineProvider';
import { motion, AnimatePresence } from 'framer-motion';
import { useState } from 'react';

// ── Zonas para el selector rápido ──────────────────────────
const QUICK_ZONES = [
  { id: 'centro', label: 'Centro', emoji: '🏘️', desc: 'Pueblo' },
  { id: 'fuerte', label: 'Fuerte', emoji: '🏛️', desc: 'UNESCO' },
  { id: 'cascadas', label: 'Cascadas', emoji: '💧', desc: 'Naranjal' },
  { id: 'higuera', label: 'Higuera', emoji: '🏔️', desc: 'Ruta Che' },
  { id: 'viñedos', label: 'Viñedos', emoji: '🍇', desc: 'Bodegas' },
];

// ── Animaciones ────────────────────────────────────────────
const bannerVariants = {
  hidden: { y: 100, opacity: 0 },
  visible: {
    y: 0,
    opacity: 1,
    transition: { type: 'spring', damping: 25, stiffness: 300 }
  },
  exit: {
    y: 100,
    opacity: 0,
    transition: { duration: 0.3, ease: [0.4, 0, 1, 1] }
  }
};

const zoneListVariants = {
  hidden: { height: 0, opacity: 0 },
  visible: {
    height: 'auto',
    opacity: 1,
    transition: { duration: 0.25, ease: EASE }
  },
  exit: {
    height: 0,
    opacity: 0,
    transition: { duration: 0.2 }
  }
};

const pillVariants = {
  hidden: { opacity: 0, scale: 0.85 },
  visible: (i: number) => ({
    opacity: 1,
    scale: 1,
    transition: { delay: i * 0.06, type: 'spring', damping: 20, stiffness: 300 }
  })
};

// ════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL
// ════════════════════════════════════════════════════════════
export function GlobalOfflineBanner() {
  const { zonaActiva, setZonaActiva } = useOfflineContext();
  const [expanded, setExpanded] = useState(true);

  const zonaLabel = zonaActiva
    ? QUICK_ZONES.find(z => z.id === zonaActiva)?.label ?? zonaActiva
    : null;

  return (
    <AnimatePresence mode="wait">
      <motion.div
        key="offline-banner"
        variants={bannerVariants}
        initial="hidden"
        animate="visible"
        exit="exit"
        className={cn(
          'fixed bottom-0 left-0 right-0 z-[300]',
          'bg-stone-900/95 backdrop-blur-xl',
          'shadow-2xl shadow-black/50',
        )}
      >
        {/* ── Neon top border ──────────────────────────────── */}
        <div className="relative h-[2px] overflow-hidden">
          <div className="absolute inset-0 bg-gradient-to-r from-transparent via-[var(--color-neon-emerald)] to-transparent opacity-60" />
          <div className="absolute inset-0 animate-pulse bg-gradient-to-r from-transparent via-[var(--color-neon-emerald)] to-transparent" />
        </div>

        {/* ── Main bar ─────────────────────────────────────── */}
        <div className="flex items-center gap-3 px-4 py-3">
          {/* Icon con glow */}
          <div className="relative">
            <div className="w-10 h-10 rounded-xl bg-[var(--color-neon-emerald)]/10 flex items-center justify-center flex-shrink-0 border border-[var(--color-neon-emerald)]/20">
              <Compass className="w-5 h-5 text-[var(--color-neon-emerald)]" />
            </div>
            <div className="absolute -top-0.5 -right-0.5 w-3 h-3 rounded-full bg-[var(--color-neon-emerald)] animate-pulse" />
          </div>

          {/* Text */}
          <div className="flex-1 min-w-0">
            <p className="text-sm font-black text-white leading-tight flex items-center gap-2">
              MODO EXPLORADOR
              <span className="text-[9px] font-black px-2 py-0.5 rounded-full bg-[var(--color-neon-emerald)]/15 text-[var(--color-neon-emerald)] border border-[var(--color-neon-emerald)]/20 uppercase tracking-wider">
                Offline
              </span>
            </p>
            <p className="text-xs text-stone-400 mt-0.5">
              {zonaLabel
                ? `Datos de ${zonaLabel} · El mapa funciona sin internet`
                : 'Descarga zonas para explorar sin conexión'}
            </p>
          </div>

          {/* Toggle zone selector */}
          <button
            onClick={() => setExpanded(!expanded)}
            className={cn(
              'p-2 rounded-xl transition-all',
              expanded
                ? 'text-[var(--color-neon-emerald)] bg-[var(--color-neon-emerald)]/10'
                : 'text-stone-400 hover:text-white hover:bg-white/10'
            )}
            aria-label={expanded ? 'Ocultar zonas' : 'Mostrar zonas'}
          >
            <MapPin className="w-4 h-4" />
          </button>
        </div>

        {/* ── Zone selector (expandible) ───────────────────── */}
        <AnimatePresence>
          {expanded && (
            <motion.div
              variants={zoneListVariants}
              initial="hidden"
              animate="visible"
              exit="exit"
              className="overflow-hidden"
            >
              <div className="px-4 pb-4 pt-1">
                <p className="text-[10px] text-stone-500 font-black uppercase tracking-wider mb-2.5">
                  Cargar datos de:
                </p>

                <div className="flex flex-wrap gap-2">
                  {QUICK_ZONES.map((zona, idx) => {
                    const isActive = zonaActiva === zona.id;

                    return (
                      <motion.button
                        key={zona.id}
                        custom={idx}
                        variants={pillVariants}
                        initial="hidden"
                        animate="visible"
                        onClick={() => setZonaActiva(isActive ? null : zona.id)}
                        className={cn(
                          'relative flex items-center gap-2 px-3.5 py-2 rounded-full text-xs font-bold transition-all',
                          'border active:scale-95',
                          isActive
                            ? 'bg-[var(--color-neon-emerald)]/15 border-[var(--color-neon-emerald)]/40 text-[var(--color-neon-emerald)] shadow-lg shadow-[var(--color-neon-emerald)]/10'
                            : 'bg-white/5 border-white/10 text-stone-300 hover:bg-white/10 hover:border-white/20',
                        )}
                      >
                        {/* Neon glow si está activa */}
                        {isActive && (
                          <motion.div
                            layoutId="neon-ring"
                            className="absolute inset-0 rounded-full border border-[var(--color-neon-emerald)]/50 shadow-[0_0_12px_var(--color-neon-emerald)]/20"
                            transition={{ type: 'spring', damping: 20, stiffness: 300 }}
                          />
                        )}
                        <span className="text-sm">{zona.emoji}</span>
                        <span>{zona.label}</span>
                        {isActive && <X className="w-3 h-3 opacity-60" />}
                      </motion.button>
                    );
                  })}
                </div>
              </div>
            </motion.div>
          )}
        </AnimatePresence>

        {/* Safe area iOS */}
        <div className="h-[env(safe-area-inset-bottom)]" />
      </motion.div>
    </AnimatePresence>
  );
}
