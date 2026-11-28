'use client';

import { useState, useEffect } from 'react';
import { Link } from '@/src/i18n/navigation';
import { ZoneCard, ZONES } from '@/components/shared/ZoneCard';
import {
  WifiOff, ArrowLeft, Download, Signal, Wifi,
  Mountain, ShieldCheck, AlertTriangle
} from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';

// ── Tipo para Network Information API ────────────────────

interface NetworkInformation {
  effectiveType?: '2g' | '3g' | '4g' | 'slow-2g';
  saveData?: boolean;
  type?: 'bluetooth' | 'cellular' | 'ethernet' | 'none' | 'wifi' | 'wimax' | 'other' | 'unknown';
}

function getNetworkInfo(): NetworkInformation | null {
  if (typeof navigator === 'undefined') return null;
  return (navigator as Navigator & { connection?: NetworkInformation }).connection
    ?? null;
}

// ── Banner de datos móviles ──────────────────────────────

function MobileDataWarning() {
  const [show, setShow] = useState(false);
  const [effectiveType, setEffectiveType] = useState<string>('');

  useEffect(() => {
    const conn = getNetworkInfo();
    if (!conn) return;

    const isMobile = conn.type === 'cellular'
      || (conn.effectiveType != null && ['2g', '3g', 'slow-2g'].includes(conn.effectiveType));

    setShow(isMobile);
    setEffectiveType(conn.effectiveType ?? 'desconocido');

    const handler = () => {
      const c = getNetworkInfo();
      if (!c) return;
      setShow(c.type === 'cellular' || (c.effectiveType != null && ['2g', '3g', 'slow-2g'].includes(c.effectiveType)));
      setEffectiveType(c.effectiveType ?? 'desconocido');
    };

    const target = conn as unknown as EventTarget;
    target.addEventListener('change', handler);
    return () => target.removeEventListener('change', handler);
  }, []);

  if (!show) return null;

  return (
    <motion.div
      initial={{ opacity: 0, y: -10 }}
      animate={{ opacity: 1, y: 0 }}
      className="flex items-start gap-3 p-4 rounded-2xl bg-amber-50 border border-amber-200 mb-8"
    >
      <AlertTriangle className="w-5 h-5 text-amber-600 flex-shrink-0 mt-0.5" />
      <div>
        <p className="text-sm font-bold text-amber-800">
          Estás usando datos móviles ({effectiveType})
        </p>
        <p className="text-xs text-amber-600 mt-1 leading-relaxed">
          Las descargas pueden consumir entre 2 y 5 MB por zona.
          Te recomendamos conectarte a WiFi del hotel antes de descargar.
        </p>
      </div>
    </motion.div>
  );
}

// ── Fallback sin conexión ────────────────────────────────

function OfflineFallback() {
  return (
    <div className="min-h-[60vh] flex flex-col items-center justify-center px-6 text-center">
      <div className="w-24 h-24 bg-emerald-100 rounded-full flex items-center justify-center mb-8">
        <WifiOff className="w-12 h-12 text-emerald-600" />
      </div>

      <h2 className="text-3xl font-black text-stone-900 tracking-tight mb-4">
        Sin conexión
      </h2>
      <p className="text-stone-500 text-lg max-w-md mb-8 leading-relaxed">
        No tienes internet. Los datos que descargaste antes están disponibles.
      </p>

      <div className="space-y-4 w-full max-w-sm">
        <Link
          href="/"
          className="flex items-center justify-center gap-3 w-full px-6 py-4 bg-emerald-600 text-white rounded-2xl font-bold hover:bg-emerald-700 transition-colors shadow-lg"
        >
          <ArrowLeft className="w-5 h-5" />
          Volver al inicio
        </Link>
      </div>
    </div>
  );
}

// ── Página principal ─────────────────────────────────────

export default function OfflinePage() {
  const [isOnline, setIsOnline] = useState(true);

  useEffect(() => {
    setIsOnline(navigator.onLine);

    const goOnline = () => setIsOnline(true);
    const goOffline = () => setIsOnline(false);

    window.addEventListener('online', goOnline);
    window.addEventListener('offline', goOffline);
    return () => {
      window.removeEventListener('online', goOnline);
      window.removeEventListener('offline', goOffline);
    };
  }, []);

  return (
    <div className="min-h-screen bg-stone-50 dark:bg-black">
      {/* Hero header */}
      <div className="relative overflow-hidden bg-gradient-to-br from-emerald-600 via-emerald-700 to-teal-800">
        {/* Decorative blobs */}
        <div className="absolute inset-0 overflow-hidden">
          <div className="absolute -top-20 -right-20 w-80 h-80 rounded-full bg-emerald-500/20 blur-3xl" />
          <div className="absolute -bottom-10 -left-10 w-60 h-60 rounded-full bg-teal-400/20 blur-3xl" />
        </div>

        <div className="relative z-10 max-w-5xl mx-auto px-6 py-16 md:py-20">
          {/* Back link */}
          <Link
            href="/"
            className="inline-flex items-center gap-2 text-emerald-200 hover:text-white text-sm font-bold transition-colors mb-8"
          >
            <ArrowLeft className="w-4 h-4" />
            Volver
          </Link>

          <div className="flex items-start gap-5">
            <div className="w-16 h-16 rounded-3xl bg-white/10 backdrop-blur-sm border border-white/20 flex items-center justify-center flex-shrink-0">
              <Download className="w-8 h-8 text-white" />
            </div>

            <div>
              <h1 className="text-4xl md:text-5xl font-black text-white tracking-tight leading-[1.1]">
                Modo Sin Conexión
              </h1>
              <p className="text-emerald-100 text-lg mt-3 max-w-lg leading-relaxed">
                Descarga las zonas antes de salir del hotel para usarlas sin internet en la montaña.
              </p>
            </div>
          </div>

          {/* Stats bar */}
          <div className="flex flex-wrap items-center gap-6 mt-10 pt-8 border-t border-white/10">
            <div className="flex items-center gap-2">
              <Mountain className="w-5 h-5 text-emerald-300" />
              <span className="text-sm font-bold text-white">5 zonas disponibles</span>
            </div>
            <div className="flex items-center gap-2">
              <ShieldCheck className="w-5 h-5 text-emerald-300" />
              <span className="text-sm font-bold text-white">Datos del estado operativo incluidos</span>
            </div>
            <div className="flex items-center gap-2">
              <Signal className="w-5 h-5 text-emerald-300" />
              <span className="text-sm font-bold text-white">Funciona sin señal</span>
            </div>
          </div>
        </div>
      </div>

      {/* Contenido */}
      <div className="max-w-5xl mx-auto px-6 py-10">
        <AnimatePresence mode="wait">
          {isOnline ? (
            <motion.div
              key="online"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
            >
              {/* Advertencia datos móviles */}
              <MobileDataWarning />

              {/* Instrucciones */}
              <div className="flex items-center gap-3 mb-8">
                <Wifi className="w-5 h-5 text-emerald-500" />
                <p className="text-sm text-stone-500 font-medium">
                  Conéctate a WiFi y presiona <strong>&quot;Descargar Zona&quot;</strong> en cada tarjeta.
                </p>
              </div>

              {/* Grid de zonas */}
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
                {ZONES.map((zona) => (
                  <ZoneCard key={zona.id} zona={zona} />
                ))}
              </div>

              {/* Footer info */}
              <div className="mt-10 p-5 rounded-2xl bg-stone-100 dark:bg-stone-900 border border-stone-200 dark:border-stone-800">
                <h3 className="text-sm font-black text-stone-700 dark:text-stone-300 mb-2">
                  ¿Cómo funciona?
                </h3>
                <ul className="space-y-2 text-sm text-stone-500 dark:text-stone-400 font-medium">
                  <li className="flex items-start gap-2">
                    <span className="text-emerald-500 font-black">1.</span>
                    Descarga las zonas que visitarás hoy.
                  </li>
                  <li className="flex items-start gap-2">
                    <span className="text-emerald-500 font-black">2.</span>
                    Los atractivos, servicios y alertas se guardan en tu celular.
                  </li>
                  <li className="flex items-start gap-2">
                    <span className="text-emerald-500 font-black">3.</span>
                    Sin señal, abre la app y navega los datos guardados.
                  </li>
                  <li className="flex items-start gap-2">
                    <span className="text-emerald-500 font-black">4.</span>
                    El estado operativo (Abierto/Cerrado) se actualiza antes de cada descarga.
                  </li>
                </ul>
              </div>
            </motion.div>
          ) : (
            <motion.div
              key="offline"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
            >
              <OfflineFallback />
            </motion.div>
          )}
        </AnimatePresence>
      </div>
    </div>
  );
}
