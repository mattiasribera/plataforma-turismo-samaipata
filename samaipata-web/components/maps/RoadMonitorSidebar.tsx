'use client';

import { useState, type ReactNode } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { Shield, ChevronUp, ChevronDown, ChevronRight, Construction, AlertTriangle } from 'lucide-react';
import { cn } from '@/lib/utils';

const EASE = [0.22, 1, 0.36, 1] as const;

interface RoadMonitorSidebarProps {
  tramos: Record<string, number>;
  onTramoClick: (zona: string) => void;
  labels: Record<string, string>;
  tramoIds: string[];
  /** Mobile only: rendered just above the bottom sheet so it moves with it (e.g. the ETA badge). */
  mobileAccessory?: ReactNode;
}

/* ── StatusDot (pulsante para bloqueados/precaución) ─────────────── */
function StatusDot({ level }: { level: number }) {
  if (level === 3) {
    return (
      <span className="relative flex h-2 w-2">
        <span className="animate-ping absolute inset-0 rounded-full bg-red-500/60" />
        <span className="relative rounded-full h-2 w-2 bg-red-500 shadow-[0_0_6px_rgba(239,68,68,0.6)]" />
      </span>
    );
  }
  if (level === 2) {
    return (
      <span className="relative flex h-2 w-2">
        <span className="animate-ping absolute inset-0 rounded-full bg-amber-500/60" />
        <span className="relative rounded-full h-2 w-2 bg-amber-500 shadow-[0_0_6px_rgba(245,158,11,0.6)]" />
      </span>
    );
  }
  return (
    <span className="h-2 w-2 rounded-full bg-emerald-500 shadow-[0_0_6px_rgba(16,185,129,0.5)]" />
  );
}

/* ── Barra de progreso segmentada (colores por tramo) ──────────── */
function SegmentedBar({ tramos, tramoIds }: { tramos: Record<string, number>; tramoIds: string[] }) {
  return (
    <div className="flex gap-1 h-1.5 rounded-full overflow-hidden">
      {tramoIds.map((z) => {
        const n = tramos[z] ?? 1;
        return (
          <div
            key={z}
            className={cn(
              'flex-1 rounded-full',
              n >= 3 ? 'bg-red-400' : n === 2 ? 'bg-amber-400' : 'bg-emerald-400',
            )}
          />
        );
      })}
    </div>
  );
}

/* ── Componente principal ───────────────────────────────────────── */
export function RoadMonitorSidebar({ tramos, onTramoClick, labels, tramoIds, mobileAccessory }: RoadMonitorSidebarProps) {
  const [expanded, setExpanded] = useState(false);

  /* Loading */
  if (!tramos || typeof tramos !== 'object') {
    return (
      <>
        {/* Mobile */}
        <div className="lg:hidden fixed bottom-[calc(6.25rem+var(--sai-bottom,0px))] md:bottom-4 inset-x-0 z-[90] pl-4 pr-[5.5rem] pointer-events-none">
          <div className="pointer-events-auto glass-premium rounded-t-3xl border-t border-x border-stone-200/20 dark:border-white/10 shadow-xl p-5 flex flex-col items-center gap-3">
            <div className="w-5 h-5 border-2 border-emerald-500/30 border-t-emerald-500 rounded-full animate-spin" />
            <p className="text-stone-400 text-[10px] font-bold uppercase tracking-widest">Cargando…</p>
          </div>
        </div>
        {/* Desktop */}
        <aside className="hidden lg:flex fixed left-4 top-24 z-[90] w-80 h-[calc(100vh-120px)] flex-col items-center justify-center glass-premium rounded-3xl border border-stone-200 dark:border-stone-800 shadow-xl">
          <div className="w-5 h-5 border-2 border-emerald-500/30 border-t-emerald-500 rounded-full animate-spin" />
          <p className="text-stone-400 text-[10px] font-bold uppercase tracking-widest text-center mt-4">Cargando…</p>
        </aside>
      </>
    );
  }

  const total = tramoIds.length;
  const blocked = tramoIds.filter((z) => (tramos[z] ?? 1) === 3).length;
  const warnings = tramoIds.filter((z) => (tramos[z] ?? 1) === 2).length;
  const good = total - blocked - warnings;

  /* ── Tramo row (compartida mobile/desktop) ────────────────────── */
  const TramoRow = ({ zona }: { zona: string }) => {
    const nivel = tramos[zona] ?? 1;
    const isBlocked = nivel === 3;
    const isWarning = nivel === 2;

    return (
      <button
        key={zona}
        onClick={() => { onTramoClick(zona); setExpanded(false); }}
        className={cn(
          'w-full flex items-center gap-3 px-3 py-2.5 rounded-2xl text-left transition-all duration-200 group min-h-[44px]',
          isBlocked
            ? 'bg-red-500/10 hover:bg-red-500/15 border border-red-500/20'
            : isWarning
              ? 'bg-amber-500/10 hover:bg-amber-500/15 border border-amber-500/20'
              : 'bg-white/50 dark:bg-white/5 hover:bg-white/80 dark:hover:bg-white/8 border border-stone-200/50 dark:border-white/5',
        )}
      >
        <div className={cn(
          'w-8 h-8 rounded-full flex items-center justify-center shrink-0',
          isBlocked ? 'bg-red-500/15' : isWarning ? 'bg-amber-500/15' : 'bg-emerald-500/15',
        )}>
          <StatusDot level={nivel} />
        </div>

        <div className="flex-1 min-w-0">
          <p className="text-sm font-medium text-stone-800 dark:text-stone-200 truncate group-hover:text-stone-950 dark:group-hover:text-white transition-colors">
            {labels[zona] || zona}
          </p>
          <span className={cn(
            'text-[10px] font-black uppercase tracking-widest',
            isBlocked ? 'text-red-400' : isWarning ? 'text-amber-400' : 'text-emerald-400',
          )}>
            {isBlocked ? 'Bloqueado' : isWarning ? 'Precaución' : 'Transitable'}
          </span>
        </div>

        {isBlocked && <Construction className="w-4 h-4 text-red-400 shrink-0" />}
        {isWarning && <AlertTriangle className="w-4 h-4 text-amber-400 shrink-0" />}
        {!isBlocked && !isWarning && <ChevronRight className="w-4 h-4 text-stone-300 dark:text-stone-600 group-hover:text-stone-400 transition-colors shrink-0" />}
      </button>
    );
  };

  /* ── Encabezado (compartido) ──────────────────────────────────── */
  const Header = ({ chevron }: { chevron?: 'up' | 'down' }) => (
    <div className="flex items-center gap-3">
      <div className="w-10 h-10 rounded-full bg-emerald-500/15 flex items-center justify-center shrink-0">
        <Shield className="w-5 h-5 text-emerald-600 dark:text-emerald-400" />
      </div>
      <div className="flex-1 min-w-0">
        <h2 className="font-display text-base font-bold text-stone-900 dark:text-stone-100 tracking-tight">Ruta RN7</h2>
        <div className="flex items-center gap-1.5 mt-0.5 flex-wrap">
          <span className="w-2 h-2 rounded-full bg-emerald-400 shrink-0" />
          <span className="text-xs text-stone-500 dark:text-stone-400">{good} libre{good !== 1 ? 's' : ''}</span>
          {blocked > 0 && (
            <>
              <span className="text-stone-300 dark:text-stone-600">·</span>
              <span className="w-2 h-2 rounded-full bg-red-400 shrink-0" />
              <span className="text-xs text-stone-500 dark:text-stone-400">{blocked} bloqueado{blocked !== 1 ? 's' : ''}</span>
            </>
          )}
          {warnings > 0 && (
            <>
              <span className="text-stone-300 dark:text-stone-600">·</span>
              <span className="w-2 h-2 rounded-full bg-amber-400 shrink-0" />
              <span className="text-xs text-stone-500 dark:text-stone-400">{warnings} alerta{warnings !== 1 ? 's' : ''}</span>
            </>
          )}
        </div>
      </div>
      {chevron === 'up' && <ChevronUp className="w-5 h-5 text-stone-400 shrink-0" />}
      {chevron === 'down' && <ChevronDown className="w-5 h-5 text-stone-400 shrink-0" />}
    </div>
  );

  return (
    <>
      {/* ════════════════════════════════════════════════════════════
           MÓVIL — Bottom sheet (colapsable)
           ════════════════════════════════════════════════════════════ */}
      {/* Sits on top of the BottomNav (~100px + safe area) and leaves the right
          column free for the EmergencyFab and map controls. */}
      <div className="lg:hidden fixed bottom-[calc(6.25rem+var(--sai-bottom,0px))] md:bottom-4 inset-x-0 z-[90] pl-3 pr-[5.5rem] pointer-events-none">
        {/* Hidden while expanded: the full list would push it under the mode toggle. */}
        {mobileAccessory && !expanded && (
          <div data-map-bottom-sheet-accessory className="mb-2 w-fit max-w-full">
            {mobileAccessory}
          </div>
        )}
        <div data-map-bottom-sheet className="pointer-events-auto glass-premium rounded-t-3xl border-t border-x border-stone-200/20 dark:border-white/10 shadow-[0_-8px_30px_rgba(0,0,0,0.08)] overflow-hidden">

          {/* Header colapsado (siempre visible) */}
          <button
            type="button"
            onClick={() => setExpanded(!expanded)}
            data-map-bottom-sheet-header
            className="w-full p-4 flex flex-col gap-3 text-left"
          >
            {/* Drag handle visual */}
            <div className="w-12 h-1.5 bg-stone-300 dark:bg-stone-600 rounded-full mx-auto" />

            <Header chevron={expanded ? 'down' : 'up'} />
            <SegmentedBar tramos={tramos} tramoIds={tramoIds} />
          </button>

          {/* Lista expandida */}
          <AnimatePresence>
            {expanded && (
              <motion.div
                initial={{ opacity: 0, height: 0 }}
                animate={{ opacity: 1, height: 'auto' }}
                exit={{ opacity: 0, height: 0 }}
                transition={{ duration: 0.3, ease: EASE }}
                className="overflow-hidden"
              >
                {/* 25rem = BottomNav offset (6.25rem) + sheet header (~7rem) + mode toggle bottom (~10.6rem) + gap,
                    so the expanded sheet never reaches the mode toggle on short phones. */}
                <div className="max-h-[min(55vh,calc(100dvh-25rem-var(--sai-bottom,0px)))] overflow-y-auto px-4 pb-4 space-y-2 scrollbar-hide">
                  {tramoIds.map((zona) => <TramoRow key={zona} zona={zona} />)}
                </div>
              </motion.div>
            )}
          </AnimatePresence>
        </div>
      </div>

      {/* ════════════════════════════════════════════════════════════
           DESKTOP — Sidebar glass flotante
           ════════════════════════════════════════════════════════════ */}
      <aside className="hidden lg:flex fixed left-4 top-24 z-[90] w-80 flex-col glass-premium rounded-3xl border border-stone-200 dark:border-stone-800 shadow-xl overflow-hidden max-h-[calc(100vh-120px)]">

        {/* Header */}
        <div className="px-5 pt-5 pb-4 border-b border-stone-200/50 dark:border-white/5">
          <Header />
          <div className="mt-4">
            <SegmentedBar tramos={tramos} tramoIds={tramoIds} />
          </div>
        </div>

        {/* Lista de tramos */}
        <nav className="flex-1 overflow-y-auto p-3 space-y-1 scrollbar-hide">
          {tramoIds.map((zona) => <TramoRow key={zona} zona={zona} />)}
        </nav>

        {/* Reportar */}
        <div className="px-4 py-3 border-t border-stone-200/50 dark:border-white/5">
          <button
            type="button"
            className="w-full flex items-center justify-center gap-2 py-2.5 rounded-2xl min-h-[44px]
                       bg-emerald-500/10 hover:bg-emerald-500/15
                       border border-emerald-500/20
                       text-emerald-600 dark:text-emerald-400 font-bold text-[10px] tracking-widest uppercase
                       transition-all active:scale-[0.98]"
          >
            <Construction className="w-3.5 h-3.5" />
            Reportar Incidente
          </button>
        </div>
      </aside>
    </>
  );
}
