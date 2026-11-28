'use client';

import Link from 'next/link';
import { motion, AnimatePresence } from 'framer-motion';
import { Search, Map, Menu, X } from 'lucide-react';
import { ThemeToggle } from '@/components/ThemeToggle';
import { cn } from '@/lib/utils';

interface MobileMenuProps {
  open: boolean;
  links: { href: string; label: string; icon: React.ElementType }[];
  ctaLink: { href: string; label: string; icon: React.ElementType };
  pathname: string;
  onClose: () => void;
}

export function MobileMenuMobileButtons({
  onSearchOpen,
  open,
  onToggle,
}: {
  onSearchOpen: () => void;
  open: boolean;
  onToggle: () => void;
}) {
  return (
    <div className="flex md:hidden items-center gap-1">
      <button type="button"
        onClick={onSearchOpen}
        aria-label="Abrir búsqueda"
        className="p-2 rounded-full text-stone-500 dark:text-stone-400 hover:text-emerald-600 dark:hover:text-emerald-400 hover:bg-stone-100 dark:hover:bg-stone-800 transition-all duration-200"
      >
        <Search className="w-5 h-5" />
      </button>
      <ThemeToggle showSolidNav={true} />
      <button type="button"
        onClick={onToggle}
        aria-label={open ? 'Cerrar menú' : 'Abrir menú'}
        className="p-2 rounded-full text-stone-500 dark:text-stone-400 hover:text-emerald-600 dark:hover:text-emerald-400 hover:bg-stone-100 dark:hover:bg-stone-800 transition-all duration-200"
      >
        {open ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
      </button>
    </div>
  );
}

export function MobileMenu({ open, links, ctaLink, pathname, onClose }: MobileMenuProps) {
  return (
    <AnimatePresence>
      {open && (
        <motion.div
          initial={{ opacity: 0, y: -10 }}
          animate={{ opacity: 1, y: 0 }}
          exit={{ opacity: 0, y: -10 }}
          transition={{ duration: 0.2 }}
          className="absolute top-full left-0 right-0 mt-2 p-4 rounded-2xl md:hidden bg-white/90 dark:bg-stone-950/90 backdrop-blur-2xl border border-white/40 dark:border-white/10 shadow-[0_8px_30px_rgb(0,0,0,0.08)] dark:shadow-[0_8px_30px_rgb(0,0,0,0.4)]"
        >
          <div className="flex flex-col gap-1">
            {links.map((link) => {
              const isActive = pathname === link.href || pathname.startsWith(link.href + '/');
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  onClick={onClose}
                  className={cn(
                    "flex items-center gap-3 px-4 py-3 rounded-xl text-sm font-medium transition-all",
                    isActive
                      ? "text-emerald-600 dark:text-emerald-400 bg-emerald-50 dark:bg-emerald-950/30"
                      : "text-stone-600 dark:text-stone-300 hover:bg-stone-100 dark:hover:bg-stone-800 hover:text-emerald-600 dark:hover:text-emerald-400"
                  )}
                >
                  <link.icon className="w-4 h-4 shrink-0" />
                  {link.label}
                </Link>
              );
            })}
            <div className="border-t border-stone-200/50 dark:border-stone-700/50 mt-2 pt-2">
              <Link
                href={ctaLink.href}
                onClick={onClose}
                className="flex items-center justify-center gap-2 w-full px-5 py-3 rounded-xl btn-gradient-primary font-bold text-sm transition-colors"
              >
                <Map className="w-4 h-4" />
                {ctaLink.label}
              </Link>
            </div>
          </div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}
