'use client';

import { useState, useEffect, useCallback } from 'react';
import { Wifi, X } from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';
import { EASE } from '@/lib/utils';

// ── Animaciones ────────────────────────────────────────────
const toastVariants = {
  hidden: { opacity: 0, y: -30, scale: 0.95, filter: 'blur(4px)' },
  visible: {
    opacity: 1, y: 0, scale: 1, filter: 'blur(0px)',
    transition: { duration: 0.4, ease: EASE }
  },
  exit: {
    opacity: 0, y: -20, scale: 0.95, filter: 'blur(4px)',
    transition: { duration: 0.3, ease: [0.4, 0, 1, 1] }
  }
};

const iconVariants = {
  hidden: { scale: 0, rotate: -90 },
  visible: {
    scale: 1, rotate: 0,
    transition: { type: 'spring', damping: 12, stiffness: 200, delay: 0.15 }
  }
};

const checkmarkVariants = {
  hidden: { pathLength: 0, opacity: 0 },
  visible: {
    pathLength: 1, opacity: 1,
    transition: { duration: 0.4, ease: 'easeOut', delay: 0.3 }
  }
};

// ════════════════════════════════════════════════════════════
// COMPONENTE
// ════════════════════════════════════════════════════════════
export function ReconnectionToast() {
  const [wasOffline, setWasOffline] = useState(false);
  const [showToast, setShowToast] = useState(false);

  const handleOnline = useCallback(() => {
    if (wasOffline) {
      setShowToast(true);
      setWasOffline(false);
      // Auto-cerrar después de 4 segundos
      setTimeout(() => setShowToast(false), 4000);
    }
  }, [wasOffline]);

  const handleOffline = useCallback(() => {
    setWasOffline(true);
  }, []);

  useEffect(() => {
    // Estado inicial
    if (!navigator.onLine) {
      setWasOffline(true);
    }

    window.addEventListener('online', handleOnline);
    window.addEventListener('offline', handleOffline);

    return () => {
      window.removeEventListener('online', handleOnline);
      window.removeEventListener('offline', handleOffline);
    };
  }, [handleOnline, handleOffline]);

  return (
    <AnimatePresence>
      {showToast && (
        <motion.div
          variants={toastVariants}
          initial="hidden"
          animate="visible"
          exit="exit"
          className="fixed top-4 left-1/2 -translate-x-1/2 z-[9999]"
        >
          <div className="flex items-center gap-3 px-5 py-3.5 rounded-2xl bg-emerald-500/15 backdrop-blur-xl border border-emerald-500/30 shadow-2xl shadow-emerald-500/10">
            {/* Icono animado */}
            <motion.div
              variants={iconVariants}
              className="w-9 h-9 rounded-full bg-emerald-500/20 flex items-center justify-center flex-shrink-0"
            >
              <Wifi className="w-4.5 h-4.5 text-emerald-400" />
            </motion.div>

            {/* Texto */}
            <div className="flex-1 min-w-0">
              <p className="text-sm font-bold text-emerald-300 leading-tight">
                Conexión restaurada
              </p>
              <p className="text-xs text-emerald-400/60 mt-0.5">
                Actualizando datos...
              </p>
            </div>

            {/* Checkmark SVG animado */}
            <motion.svg
              width="20" height="20" viewBox="0 0 24 24" fill="none"
              className="flex-shrink-0"
            >
              <motion.path
                d="M5 13l4 4L19 7"
                stroke="#34d399"
                strokeWidth="2.5"
                strokeLinecap="round"
                strokeLinejoin="round"
                variants={checkmarkVariants}
                initial="hidden"
                animate="visible"
              />
            </motion.svg>

            {/* Cerrar */}
            <button
              onClick={() => setShowToast(false)}
              className="p-1.5 rounded-lg text-emerald-400/50 hover:text-emerald-300 hover:bg-emerald-500/10 transition-colors ml-1"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          </div>

          {/* Neon bottom glow */}
          <div className="absolute -bottom-1 left-1/2 -translate-x-1/2 w-3/4 h-[2px] rounded-full bg-emerald-400/30 blur-sm" />
        </motion.div>
      )}
    </AnimatePresence>
  );
}
