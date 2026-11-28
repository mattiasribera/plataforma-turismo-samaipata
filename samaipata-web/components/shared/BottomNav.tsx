'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useLocale } from 'next-intl';
import { useTranslations } from 'next-intl';
import { Home, MapPin, BedDouble, Newspaper, Map } from 'lucide-react';
import { cn } from '@/lib/utils';

const BOTTOM_NAV_ITEMS = [
  { href: '/', labelKey: 'inicio', icon: Home },
  { href: '/atractivos', labelKey: 'atractivos', icon: MapPin },
  { href: '/servicios', labelKey: 'servicios', icon: BedDouble },
  { href: '/noticias', labelKey: 'noticias', icon: Newspaper },
];

export function BottomNav() {
  const t = useTranslations('Navbar');
  const locale = useLocale();
  const pathname = usePathname();

  return (
    <nav aria-label="Principal"
      className="fixed bottom-0 left-0 right-0 z-[50] md:hidden
                 flex justify-around items-center
                 px-2 pb-[calc(0.75rem+env(safe-area-inset-bottom,0px))] pt-3
                 bg-stone-950/90 backdrop-blur-xl
                 border-t border-stone-800
                 shadow-[0_-10px_40px_rgba(0,0,0,0.3)]"
    >
      {BOTTOM_NAV_ITEMS.map(({ href, labelKey, icon: Icon }) => {
        const fullHref = `/${locale}${href}`;
        const isActive = pathname === fullHref || (href !== '/' && pathname.startsWith(fullHref + '/'));
        return (
          <Link
            key={href}
            href={fullHref}
            className={cn(
              "flex flex-col items-center gap-0.5 px-4 py-1.5 rounded-2xl transition-all",
              "min-w-[48px] min-h-[48px] justify-center",
              isActive ? "text-emerald-400" : "text-stone-500 hover:text-stone-300"
            )}
            aria-current={isActive ? 'page' : undefined}
          >
            <Icon className="w-5 h-5" />
            <span className="text-[9px] font-bold uppercase tracking-widest">
              {t(labelKey)}
            </span>
          </Link>
        );
      })}
      <Link
        href={`/${locale}/mapa`}
        className="flex flex-col items-center gap-0.5 px-4 py-1.5 rounded-2xl transition-all
                   min-w-[48px] min-h-[48px] justify-center
                   text-emerald-500 hover:text-emerald-400"
      >
        <div className="w-10 h-10 rounded-full bg-emerald-600 flex items-center justify-center shadow-lg shadow-emerald-500/20 -mt-1.5">
          <Map className="w-5 h-5 text-white" />
        </div>
        <span className="text-[9px] font-bold uppercase tracking-widest text-emerald-500">
          {t('mapa')}
        </span>
      </Link>
    </nav>
  );
}
