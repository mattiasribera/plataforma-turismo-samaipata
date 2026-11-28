'use client';

import Link from 'next/link';
import { cn } from '@/lib/utils';
import { Map, Search } from 'lucide-react';
import { ThemeToggle } from '@/components/ThemeToggle';

interface DesktopNavProps {
  links: { href: string; label: string; icon: React.ElementType }[];
  ctaLink: { href: string; label: string; icon: React.ElementType };
  pathname: string;
  onSearchOpen: () => void;
}

export function DesktopNav({ links, ctaLink, pathname, onSearchOpen }: DesktopNavProps) {
  return (
    <>
      <div className="hidden md:flex items-center gap-1">
        {links.map((link) => {
          const isActive = pathname === link.href || pathname.startsWith(link.href + '/');
          return (
            <Link
              key={link.href}
              href={link.href}
              className={cn(
                "px-3 py-1.5 text-sm font-medium tracking-wide rounded-full transition-all duration-200",
                isActive
                  ? "text-emerald-600 dark:text-emerald-400"
                  : "text-stone-600 dark:text-stone-300 hover:text-emerald-600 dark:hover:text-emerald-400"
              )}
            >
              {link.label}
            </Link>
          );
        })}
      </div>

      <div className="hidden md:flex items-center gap-1.5">
        <Link
          href={ctaLink.href}
          className="flex items-center gap-1.5 px-5 py-2 rounded-full btn-gradient-primary text-sm font-bold tracking-wide shadow-lg hover:scale-105 active:scale-95 transition-all duration-300"
        >
          <Map className="w-4 h-4 shrink-0" />
          <span>{ctaLink.label}</span>
        </Link>

        <button type="button"
          onClick={onSearchOpen}
          aria-label="Abrir búsqueda"
          className="p-2 rounded-full text-stone-500 dark:text-stone-400 hover:text-emerald-600 dark:hover:text-emerald-400 hover:bg-stone-100 dark:hover:bg-stone-800 transition-all duration-200"
        >
          <Search className="w-5 h-5" />
        </button>

        <ThemeToggle showSolidNav={true} />
      </div>
    </>
  );
}
