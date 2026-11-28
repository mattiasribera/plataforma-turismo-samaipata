'use client';

import { useState, useEffect } from 'react';
import { useLocale } from 'next-intl';
import { useTranslations } from 'next-intl';
import { Map, Home, MapPin, BedDouble, Newspaper } from 'lucide-react';

interface NavLink {
  href: string;
  label: string;
  icon: React.ElementType;
}

export function useScrollState() {
  const [scrolled, setScrolled] = useState(false);

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 100);
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

  return { scrolled };
}

export function NavLinks() {
  const t = useTranslations('Navbar');
  const locale = useLocale();

  const localePath = (path: string) => `/${locale}${path}`;

  const links: NavLink[] = [
    { href: localePath('/'), label: t('inicio'), icon: Home },
    { href: localePath('/atractivos'), label: t('atractivos'), icon: MapPin },
    { href: localePath('/servicios'), label: t('servicios'), icon: BedDouble },
    { href: localePath('/noticias'), label: t('noticias'), icon: Newspaper },
  ];

  const ctaLink = { href: localePath('/mapa'), label: t('mapa'), icon: Map };

  return { links, ctaLink };
}
