'use client';

import React from 'react';
import { useState, useEffect, useCallback, useRef } from 'react';
import { useRouter } from 'next/navigation';
import { Command } from 'cmdk';
import { Search, MapPin, BedDouble, Home, Map, ArrowRight, Loader2, X } from 'lucide-react';
import { buscarGlobal, type SearchResult } from '@/lib/api-client';
import { logBusqueda } from '@/lib/api/busquedas';
import { useDebounce } from '@/hooks/use-debounce';
import { motion } from 'framer-motion';
import { useLocale } from 'next-intl';
import { sanitizeHtml } from '@/lib/server-sanitize';

const staticItems = [
  { label: 'Inicio', href: '/', icon: Home },
  { label: 'Mapa Interactivo', href: '/mapa', icon: Map },
  { label: 'Atractivos (Tesoros)', href: '/atractivos', icon: MapPin },
  { label: 'Servicios (Hospitalidad)', href: '/servicios', icon: BedDouble },
];

interface CommandMenuProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

export function CommandMenu({ open, onOpenChange }: CommandMenuProps) {
  const router = useRouter();
  const locale = useLocale();
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<SearchResult[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const debouncedQuery = useDebounce(query, 300);
  const zeroResultTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const hasLoggedRef = useRef(false);
  const lastQueryRef = useRef<string>('');
  const lastResultsCountRef = useRef<number>(0);

  const logSearch = useCallback((termino: string, count: number) => {
    if (!termino || termino.trim().length < 2) return;
    if (termino === lastQueryRef.current && count === lastResultsCountRef.current) return;
    lastQueryRef.current = termino;
    lastResultsCountRef.current = count;
    hasLoggedRef.current = true;
    logBusqueda(termino.trim().toLowerCase(), count);
  }, []);

  useEffect(() => {
    if (zeroResultTimer.current) {
      clearTimeout(zeroResultTimer.current);
      zeroResultTimer.current = null;
    }
    if (!debouncedQuery.trim() || debouncedQuery.trim().length < 2) {
      setResults([]);
      return;
    }
    setIsLoading(true);
    buscarGlobal(debouncedQuery, 8)
      .then((data) => {
        setResults(data);
        if (data.length === 0) {
          zeroResultTimer.current = setTimeout(() => {
            logSearch(debouncedQuery, 0);
          }, 2000);
        }
      })
      .catch(() => setResults([]))
      .finally(() => setIsLoading(false));
  }, [debouncedQuery, logSearch]);

  useEffect(() => {
    const down = (e: KeyboardEvent) => {
      if (e.key === 'k' && (e.metaKey || e.ctrlKey)) {
        e.preventDefault();
        onOpenChange(!open);
      }
    };
    document.addEventListener('keydown', down);
    return () => document.removeEventListener('keydown', down);
  }, [open, onOpenChange]);

  const handleSelect = useCallback((href: string) => {
    if (!hasLoggedRef.current && query.trim().length >= 2) {
      logSearch(query, results.length);
    }
    hasLoggedRef.current = false;
    router.push('/' + locale + (href.startsWith('/') ? href : '/' + href));
    onOpenChange(false);
    setQuery('');
    setResults([]);
    lastQueryRef.current = '';
    lastResultsCountRef.current = 0;
  }, [router, onOpenChange, query, results.length, logSearch, locale]);

  const handleKeyDown = useCallback((e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && query.trim().length >= 2 && !hasLoggedRef.current) {
      logSearch(query, results.length);
      hasLoggedRef.current = true;
    }
  }, [query, results.length, logSearch]);

  useEffect(() => {
    if (!open) {
      setQuery('');
      setResults([]);
      hasLoggedRef.current = false;
      lastQueryRef.current = '';
      lastResultsCountRef.current = 0;
      if (zeroResultTimer.current) {
        clearTimeout(zeroResultTimer.current);
        zeroResultTimer.current = null;
      }
    }
  }, [open]);

  if (!open) return null;

  return (
    <React.Fragment>
      <motion.div
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        className="fixed inset-0 z-[200] bg-black/60 backdrop-blur-sm"
        onClick={() => onOpenChange(false)}
      />
      <motion.div
        initial={{ opacity: 0, y: 20 }}
        animate={{ opacity: 1, y: 0 }}
        exit={{ opacity: 0, y: 20 }}
        transition={{ duration: 0.2 }}
        className="fixed inset-x-0 bottom-0 sm:inset-auto sm:left-1/2 sm:top-[20vh] sm:max-w-xl sm:-translate-x-1/2 sm:px-4 z-[201] w-full"
      >
        <Command
          className="sm:rounded-2xl rounded-t-3xl bg-white dark:bg-stone-900 border border-stone-200 dark:border-stone-700 overflow-hidden shadow-2xl sm:shadow-2xl flex flex-col max-h-[90dvh] sm:max-h-none"
          onKeyDown={handleKeyDown}
        >
          <div className="flex items-center gap-3 px-4 py-3 border-b border-stone-200 dark:border-stone-700 shrink-0">
            <Search className="w-5 h-5 text-stone-400 shrink-0" />
            <Command.Input
              value={query}
              onValueChange={setQuery}
              placeholder="Buscar atractivos, servicios..."
              className="flex-1 bg-transparent text-stone-900 dark:text-stone-100 placeholder:text-stone-400 outline-none text-base min-h-[44px]"
              autoFocus
            />
            {isLoading ? (
              <Loader2 className="w-5 h-5 text-stone-400 animate-spin shrink-0" />
            ) : (
              <button
                type="button"
                onClick={() => onOpenChange(false)}
                aria-label="Cerrar búsqueda"
                className="flex items-center justify-center w-10 h-10 rounded-full bg-stone-100 dark:bg-stone-800 text-stone-500 hover:bg-stone-200 dark:hover:bg-stone-700 shrink-0 transition-colors -mr-1"
              >
                <X className="w-5 h-5" />
              </button>
            )}
          </div>

          <Command.List className="flex-1 overflow-y-auto p-2 max-h-[60vh] sm:max-h-[360px]">
            {query.trim().length < 2 && (
              <Command.Empty className="py-8 text-center text-sm text-stone-400">
                Escribe al menos 2 caracteres para buscar...
              </Command.Empty>
            )}

            {query.trim().length >= 2 && !isLoading && results.length === 0 && (
              <Command.Empty className="py-8 text-center text-sm text-stone-400">
                No se encontraron resultados para &quot;{query}&quot;
              </Command.Empty>
            )}

            {!query && (
              <Command.Group heading="Navegación Rápida" className="px-2">
                {staticItems.map((item) => (
                  <Command.Item
                    key={item.href}
                    value={item.label}
                    onSelect={() => handleSelect(item.href)}
                    className="flex items-center gap-3 px-3 py-3 rounded-xl cursor-pointer hover:bg-stone-100 dark:hover:bg-stone-800 data-[selected=true]:bg-emerald-50 dark:data-[selected=true]:bg-emerald-900/30 data-[selected=true]:text-emerald-700 dark:data-[selected=true]:text-emerald-300 transition-colors group"
                  >
                    <item.icon className="w-5 h-5 text-stone-400 group-hover:text-emerald-600 dark:group-hover:text-emerald-400 transition-colors shrink-0" />
                    <span className="flex-1 font-medium text-stone-700 dark:text-stone-200">{item.label}</span>
                    <ArrowRight className="w-4 h-4 text-stone-300 group-hover:text-emerald-500 transition-colors shrink-0" />
                  </Command.Item>
                ))}
              </Command.Group>
            )}

            {results.length > 0 && (
              <Command.Group heading={'Resultados (' + results.length + ')'} className="px-2 pt-2">
                {results.map((result) => {
                  const isAtractivo = result.tipo === 'Atractivo';
                  return (
                    <Command.Item
                      key={result.tipo + '-' + result.id}
                      value={result.titulo + ' ' + result.tipo}
                      onSelect={() => handleSelect('/' + result.tipo.toLowerCase() + 's/' + result.slug)}
                      className="flex items-start gap-3 px-3 py-3 rounded-xl cursor-pointer hover:bg-stone-100 dark:hover:bg-stone-800 data-[selected=true]:bg-emerald-50 dark:data-[selected=true]:bg-emerald-900/30 transition-colors group"
                    >
                      <div className={'p-1.5 rounded-lg shrink-0 mt-0.5 ' + (isAtractivo ? 'bg-emerald-100 text-emerald-600 dark:bg-emerald-900/40 dark:text-emerald-400' : 'bg-amber-100 text-amber-600 dark:bg-amber-900/40 dark:text-amber-400')}>
                        {isAtractivo ? <MapPin className="w-4 h-4" /> : <BedDouble className="w-4 h-4" />}
                      </div>
                      <div className="flex-1 min-w-0">
                        <div className="font-semibold text-stone-800 dark:text-stone-100 text-sm group-hover:text-emerald-700 dark:group-hover:text-emerald-300 transition-colors line-clamp-1">
                          {result.titulo}
                        </div>
                        {/* Search result snippet - SANITIZED */}
                        <div className="text-xs text-stone-500 dark:text-stone-400 leading-relaxed line-clamp-2 mt-0.5" dangerouslySetInnerHTML={{ __html: sanitizeHtml(result.snippet) }} />
                        <div className="text-[10px] text-stone-400 dark:text-stone-500 uppercase tracking-wider mt-1 font-medium">
                          {result.tipo}
                        </div>
                      </div>
                      <ArrowRight className="w-4 h-4 text-stone-300 group-hover:text-emerald-500 transition-colors shrink-0 mt-2" />
                    </Command.Item>
                  );
                })}
              </Command.Group>
            )}
          </Command.List>

          <div className="hidden sm:flex items-center gap-4 px-4 py-2.5 border-t border-stone-200 dark:border-stone-700 text-xs text-stone-400 shrink-0">
            <span className="flex items-center gap-1">
              <kbd className="px-1.5 py-0.5 bg-stone-100 dark:bg-stone-800 rounded border border-stone-200 dark:border-stone-600">↵</kbd>
              seleccionar
            </span>
            <span className="flex items-center gap-1">
              <kbd className="px-1.5 py-0.5 bg-stone-100 dark:bg-stone-800 rounded border border-stone-200 dark:border-stone-600">↑↓</kbd>
              navegar
            </span>
            <span className="flex items-center gap-1">
              <kbd className="px-1.5 py-0.5 bg-stone-100 dark:bg-stone-800 rounded border border-stone-200 dark:border-stone-600">esc</kbd>
              cerrar
            </span>
          </div>

          <div className="sm:hidden px-4 py-3 border-t border-stone-200 dark:border-stone-700">
            <button
              type="button"
              onClick={() => onOpenChange(false)}
              className="w-full py-3 rounded-xl bg-stone-100 dark:bg-stone-800 text-stone-600 dark:text-stone-300 font-bold text-sm min-h-[44px]"
            >
              Cancelar
            </button>
          </div>
        </Command>
      </motion.div>
    </React.Fragment>
  );
}
