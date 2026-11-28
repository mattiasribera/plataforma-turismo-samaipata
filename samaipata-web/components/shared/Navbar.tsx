'use client';

import { useState } from 'react';
import { Link } from '@/src/i18n/navigation';
import { usePathname } from 'next/navigation';
import { CommandMenu } from './CommandMenu';
import { motion } from 'framer-motion';
import { useTranslations } from 'next-intl';
import { Map } from 'lucide-react';
import { cn, EASE } from '@/lib/utils';
import { NavLinks, useScrollState } from './NavLinks';
import { DesktopNav } from './DesktopNav';
import { MobileMenu, MobileMenuMobileButtons } from './MobileMenu';

export function Navbar() {
  const [searchOpen, setSearchOpen] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const pathname = usePathname();
  const t = useTranslations('Navbar');
  const { scrolled } = useScrollState();
  const { links, ctaLink } = NavLinks();

  return (
    <>
      <motion.nav
        initial={{ y: -80 }}
        animate={{ y: 0 }}
        transition={{ duration: 0.6, ease: EASE }}
        className="fixed inset-x-0 mx-auto max-w-6xl w-[95%] lg:w-[90%] z-[100]"
      >
        <div
          style={{ top: 'calc(var(--sai-top, 0px) + 0.75rem)' }}
          className={cn(
            "relative rounded-full backdrop-blur-2xl border px-5 lg:px-6 py-2 lg:py-3 overflow-hidden transition-all duration-500",
            scrolled
              ? "bg-white/70 dark:bg-stone-950/70 border-white/40 dark:border-white/10 shadow-[0_8px_30px_rgb(0,0,0,0.08)] dark:shadow-[0_8px_30px_rgb(0,0,0,0.4)]"
              : "bg-transparent border-transparent shadow-none"
          )}
        >
          <div className="flex items-center justify-between">
            {/* Logo */}
            <Link href="/" aria-label={t('logoLabel')} className="flex items-center gap-3 group">
              <div className="w-10 h-10 rounded-xl bg-emerald-600 flex items-center justify-center shadow-lg shrink-0">
                <Map className="w-5 h-5 text-white group-hover:rotate-12 transition-transform" />
              </div>
              <div className="hidden sm:flex flex-col">
                <span className="font-display font-black text-xl tracking-tighter text-stone-900 dark:text-white leading-none">
                  Samaipata<span className="text-emerald-600">.</span>
                </span>
              </div>
            </Link>

            <DesktopNav
              links={links}
              ctaLink={ctaLink}
              pathname={pathname}
              onSearchOpen={() => setSearchOpen(true)}
            />

            <MobileMenuMobileButtons
              onSearchOpen={() => setSearchOpen(true)}
              open={mobileMenuOpen}
              onToggle={() => setMobileMenuOpen(!mobileMenuOpen)}
            />
          </div>
        </div>

        <MobileMenu
          open={mobileMenuOpen}
          links={links}
          ctaLink={ctaLink}
          pathname={pathname}
          onClose={() => setMobileMenuOpen(false)}
        />
      </motion.nav>

      <CommandMenu open={searchOpen} onOpenChange={setSearchOpen} />
    </>
  );
}
