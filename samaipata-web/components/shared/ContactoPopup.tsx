'use client';

import { useState, useEffect, useCallback, useRef } from 'react';
import { X, Mail, Send, CheckCircle } from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslations } from 'next-intl';
import { cn } from '@/lib/utils';
import apiClient from '@/lib/api-client';

const POPUP_KEY = 'lead_popup_dismissed';
const POPUP_DELAY = 15000;

export function ContactoPopup() {
  const t = useTranslations('LeadPopup');
  const [visible, setVisible] = useState(false);
  const [nombre, setNombre] = useState('');
  const [email, setEmail] = useState('');
  const [telefono, setTelefono] = useState('');
  const [mensaje, setMensaje] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const popupRef = useRef<HTMLDivElement>(null);
  const previousFocus = useRef<HTMLElement | null>(null);

  useEffect(() => {
    const dismissed = localStorage.getItem(POPUP_KEY);
    if (dismissed) return;

    const timer = setTimeout(() => {
      setVisible(true);
    }, POPUP_DELAY);

    return () => clearTimeout(timer);
  }, []);

  useEffect(() => {
    if (visible) {
      previousFocus.current = document.activeElement as HTMLElement;
      setTimeout(() => popupRef.current?.querySelector<HTMLElement>('input,button')?.focus(), 100);
    } else if (previousFocus.current) {
      previousFocus.current.focus();
    }
  }, [visible]);

  const dismiss = useCallback(() => {
    setVisible(false);
    localStorage.setItem(POPUP_KEY, '1');
  }, []);

  const handleKeyDown = useCallback((e: React.KeyboardEvent) => {
    if (e.key === 'Escape') dismiss();
    if (e.key === 'Tab' && popupRef.current) {
      const focusable = popupRef.current.querySelectorAll<HTMLElement>('input,button,[tabindex]:not([tabindex="-1"])');
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last?.focus(); }
      else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first?.focus(); }
    }
  }, [dismiss]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!email || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      setError('Ingresa un correo válido');
      return;
    }
    setError('');
    setLoading(true);
    try {
      await apiClient.post('/contactos', { nombre, email, telefono, mensaje, origen: 'popup_homepage' });
      setSubmitted(true);
      localStorage.setItem(POPUP_KEY, '1');
      setTimeout(() => setVisible(false), 2500);
    } catch {
      setError('Error al enviar. Intenta de nuevo.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <AnimatePresence>
      {visible && (
        <motion.div
          ref={popupRef}
          onKeyDown={handleKeyDown}
          initial={{ opacity: 0, y: 60, scale: 0.9 }}
          animate={{ opacity: 1, y: 0, scale: 1 }}
          exit={{ opacity: 0, y: 40, scale: 0.95 }}
          transition={{ type: 'spring', stiffness: 400, damping: 30 }}
          className="fixed bottom-6 right-6 z-[200] w-[95vw] max-w-sm"
          role="dialog"
          aria-modal="true"
          aria-label="Boletín informativo"
        >
          <div className="relative bg-white dark:bg-stone-900 rounded-3xl shadow-2xl border border-stone-200 dark:border-stone-700 overflow-hidden">
            <button
              onClick={dismiss}
              aria-label="Cerrar"
              className="absolute top-4 right-4 p-1.5 rounded-full text-stone-400 hover:text-stone-600 dark:hover:text-stone-200 hover:bg-stone-100 dark:hover:bg-stone-800 transition-all"
            >
              <X className="w-4 h-4" />
            </button>

            <div className="p-8">
              {!submitted ? (
                <>
                  <div className="mb-6">
                    <div className="w-14 h-14 bg-emerald-100 dark:bg-emerald-900/40 rounded-2xl flex items-center justify-center mb-4">
                      <Mail className="w-7 h-7 text-emerald-600 dark:text-emerald-400" />
                    </div>
                    <h3 className="text-xl font-black text-stone-900 dark:text-stone-100 tracking-tight leading-tight">
                      {t('title')}
                    </h3>
                    <p className="mt-2 text-sm text-stone-500 dark:text-stone-400 leading-relaxed">
                      {t('description')}
                    </p>
                  </div>

                  <form onSubmit={handleSubmit} className="space-y-3">
                    <input
                      type="text"
                      value={nombre}
                      onChange={(e) => setNombre(e.target.value)}
                      placeholder="Tu nombre"
                      className={cn(
                        'w-full px-4 py-3.5 rounded-xl border text-sm font-medium transition-all outline-none',
                        'bg-stone-50 dark:bg-stone-800 text-stone-900 dark:text-stone-100',
                        'border-stone-200 dark:border-stone-700',
                        'focus:border-emerald-400 focus:ring-2 focus:ring-emerald-100 dark:focus:ring-emerald-900/50'
                      )}
                      aria-label="Nombre"
                    />
                    <input
                      type="email"
                      value={email}
                      onChange={(e) => { setEmail(e.target.value); setError(''); }}
                      placeholder={t('placeholder')}
                      className={cn(
                        'w-full px-4 py-3.5 rounded-xl border text-sm font-medium transition-all outline-none',
                        'bg-stone-50 dark:bg-stone-800 text-stone-900 dark:text-stone-100',
                        'border-stone-200 dark:border-stone-700',
                        'focus:border-emerald-400 focus:ring-2 focus:ring-emerald-100 dark:focus:ring-emerald-900/50',
                        error ? 'border-red-400' : ''
                      )}
                      aria-label="Correo electrónico"
                    />
                    {error && (
                      <p className="text-xs text-red-500 font-medium">{error}</p>
                    )}
                    <input
                      type="tel"
                      value={telefono}
                      onChange={(e) => setTelefono(e.target.value)}
                      placeholder="Teléfono (opcional)"
                      className={cn(
                        'w-full px-4 py-3.5 rounded-xl border text-sm font-medium transition-all outline-none',
                        'bg-stone-50 dark:bg-stone-800 text-stone-900 dark:text-stone-100',
                        'border-stone-200 dark:border-stone-700',
                        'focus:border-emerald-400 focus:ring-2 focus:ring-emerald-100 dark:focus:ring-emerald-900/50'
                      )}
                      aria-label="Teléfono"
                    />
                    <textarea
                      value={mensaje}
                      onChange={(e) => setMensaje(e.target.value)}
                      placeholder="Mensaje (opcional)"
                      rows={3}
                      className={cn(
                        'w-full px-4 py-3.5 rounded-xl border text-sm font-medium transition-all outline-none resize-none',
                        'bg-stone-50 dark:bg-stone-800 text-stone-900 dark:text-stone-100',
                        'border-stone-200 dark:border-stone-700',
                        'focus:border-emerald-400 focus:ring-2 focus:ring-emerald-100 dark:focus:ring-emerald-900/50'
                      )}
                      aria-label="Mensaje"
                    />
                    <button
                      type="submit"
                      disabled={loading}
                      className="w-full flex items-center justify-center gap-2 bg-emerald-500 hover:bg-emerald-600 active:scale-[0.98] text-white py-3.5 rounded-xl font-black text-sm uppercase tracking-wider transition-all disabled:opacity-60 shadow-lg shadow-emerald-500/20"
                    >
                      {loading ? (
                        <div className="w-5 h-5 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                      ) : (
                          <>
                          <Send className="w-4 h-4" />
                          {t('submit')}
                        </>
                      )}
                    </button>
                  </form>

                  <p className="mt-3 text-center text-[10px] text-stone-400 font-medium">
                    {t('noSpam')}
                  </p>
                </>
              ) : (
                <motion.div
                  initial={{ opacity: 0, scale: 0.8 }}
                  animate={{ opacity: 1, scale: 1 }}
                  className="py-6 text-center"
                >
                  <div className="w-16 h-16 bg-emerald-100 dark:bg-emerald-900/40 rounded-full flex items-center justify-center mx-auto mb-4">
                    <CheckCircle className="w-8 h-8 text-emerald-600 dark:text-emerald-400" />
                  </div>
                  <h3 className="text-lg font-black text-stone-900 dark:text-stone-100">{t('success')}</h3>
                  <p className="mt-2 text-sm text-stone-500 dark:text-stone-400">
                    {t('successMsg')}
                  </p>
                </motion.div>
              )}
            </div>
          </div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}
