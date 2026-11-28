'use client';

import { motion, useScroll, useTransform } from 'framer-motion';
import { ChevronDown } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { EASE } from '@/lib/utils';
import { Link } from '@/src/i18n/navigation';


interface HeroSectionProps {
  heroImage1?: string;
  heroImage2?: string;
  heroImage3?: string;
}

// Local images bundled in /public: used when PortalConfig has no URL or it fails to load.
const FALLBACK_HERO_1 = '/images/hero-atractivos.jpg';
const FALLBACK_HERO_2 = '/images/hero-servicios.jpg';
const FALLBACK_HERO_3 = '/images/hero-samaipata.jpg';

interface HeroImageProps {
  src?: string;
  fallbackSrc: string;
  alt: string;
}

/**
 * Hero image that swaps to a local fallback on load error and, if that also
 * fails, renders nothing so the container's gradient background shows through.
 */
function HeroImage({ src, fallbackSrc, alt }: HeroImageProps) {
  const [currentSrc, setCurrentSrc] = useState(src || fallbackSrc);
  const [failed, setFailed] = useState(false);
  const imgRef = useRef<HTMLImageElement>(null);

  const handleError = () => {
    if (currentSrc !== fallbackSrc) setCurrentSrc(fallbackSrc);
    else setFailed(true);
  };

  // A server-rendered <img> can fail before hydration attaches onError; detect it on mount.
  useEffect(() => {
    const img = imgRef.current;
    if (img && img.complete && img.naturalWidth === 0 && img.getAttribute('src')) handleError();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  if (failed) return null;

  return (
    <img
      ref={imgRef}
      src={currentSrc}
      alt={alt}
      onError={handleError}
      className="absolute inset-0 w-full h-full object-cover"
    />
  );
}

/** Returns the URL only if it differs from the ones already used, so slots do not repeat. */
function uniqueUrl(url: string | undefined, used: Array<string | undefined>): string | undefined {
  return url && !used.includes(url) ? url : undefined;
}

const HERO_GRADIENT = 'bg-gradient-to-br from-emerald-900 via-stone-800 to-amber-900';

export function HeroSection({ heroImage1, heroImage2, heroImage3 }: HeroSectionProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const { scrollYProgress } = useScroll({
    target: containerRef,
    offset: ['start start', 'end start'],
  });

  // Parallax: imagen baja 25%, texto sube 15%
  const imageY = useTransform(scrollYProgress, [0, 1], ['0%', '25%']);
  const textY = useTransform(scrollYProgress, [0, 1], ['0%', '-15%']);
  const opacity = useTransform(scrollYProgress, [0, 0.6], [1, 0]);

  const image2 = uniqueUrl(heroImage2, [heroImage1]);
  const image3 = uniqueUrl(heroImage3, [heroImage1, heroImage2]);

  return (
    <section
      ref={containerRef}
      className="relative min-h-[100dvh] overflow-hidden bg-black"
    >
      {/* ═══ CAPA 0: Imagen flotante (derecha) — DETRÁS del texto ═══ */}
      <motion.div
        style={{ y: imageY }}
        className="absolute top-[10%] right-0 w-[48vw] h-[65vh] z-[1] hidden lg:block"
      >
        <motion.div
          initial={{ opacity: 0, x: 80 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 1.4, delay: 0.6, ease: EASE }}
          className={`relative w-full h-full rounded-l-[2rem] overflow-hidden shadow-2xl ${HERO_GRADIENT}`}
          style={{ transform: 'rotate(-2deg)', boxShadow: '0 25px 50px rgba(0,0,0,0.4)' }}
        >
          <HeroImage
            key={heroImage1}
            src={heroImage1}
            fallbackSrc={FALLBACK_HERO_1}
            alt="Paisaje de Samaipata — valles andinos"
          />
          <div className="absolute inset-0 bg-gradient-to-l from-transparent via-transparent to-black/60" />
          <div className="absolute inset-0 bg-gradient-to-t from-black/40 to-transparent" />
        </motion.div>

        {/* Imagen secundaria superpuesta con borde negro */}
        <motion.div
          initial={{ opacity: 0, y: 50, scale: 0.9 }}
          animate={{ opacity: 1, y: 0, scale: 1 }}
          transition={{ duration: 1, delay: 1.2, ease: EASE }}
          className={`absolute -bottom-12 -left-16 w-[20vw] h-[24vh] rounded-2xl overflow-hidden border-4 border-black shadow-2xl ${HERO_GRADIENT}`}
        >
          <HeroImage
            key={image2}
            src={image2}
            fallbackSrc={FALLBACK_HERO_2}
            alt="Cascada cristalina en Samaipata"
          />
        </motion.div>
      </motion.div>

        {/* ═══ CAPA 1: Contenido Principal — z-10 ENCIMA ═══ */}
      <motion.div
        style={{ y: textY, opacity }}
        className="relative z-10 flex flex-col justify-center items-start px-5 sm:px-8 md:px-12 lg:px-20 pt-28 sm:pt-36 pb-24 min-h-[100dvh]"
      >
        {/* Línea editorial superior */}
        <motion.p
          initial={{ opacity: 0, x: -40 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 0.8, delay: 0.2, ease: EASE }}
          className="text-[9px] sm:text-[10px] md:text-xs font-black uppercase tracking-[0.3em] text-white/15 mb-6 sm:mb-10"
        >
          Patrimonio de la Humanidad — Santa Cruz, Bolivia
        </motion.p>

        {/* ═══ TÍTULO GIGANTE — editorial masivo ═══ */}
        <div className="relative w-full max-w-[90vw] lg:max-w-[55vw]">
          <motion.h1
            initial={{ opacity: 0, y: 80 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 1.2, delay: 0.4, ease: EASE }}
            className="font-black uppercase select-none text-white text-massive"
          >
            SAMA
            <br />
            <span className="inline-flex items-baseline gap-2 sm:gap-4">
              <span>IPATA</span>
              {/* Imagen incrustada dentro del título */}
              <motion.span
                initial={{ opacity: 0, scale: 0.7, rotate: -5 }}
                animate={{ opacity: 1, scale: 1, rotate: 0 }}
                transition={{ duration: 0.8, delay: 1.2, ease: EASE }}
                className={`relative hidden sm:inline-block rounded-xl overflow-hidden shadow-xl ${HERO_GRADIENT}`}
                style={{
                  width: 'clamp(3.5rem, 12vw, 10rem)',
                  height: 'clamp(2.5rem, 6vw, 5.5rem)',
                }}
              >
                <HeroImage
                  key={image3}
                  src={image3}
                  fallbackSrc={FALLBACK_HERO_3}
                  alt="El Fuerte de Samaipata — piedra tallada precolombina"
                />
              </motion.span>
            </span>
          </motion.h1>

          {/* Línea decorativa vertical */}
          <motion.div
            initial={{ scaleY: 0 }}
            animate={{ scaleY: 1 }}
            transition={{ duration: 1.2, delay: 0.8, ease: EASE }}
            className="absolute -left-5 top-0 w-[2px] h-full bg-white/8 origin-top hidden lg:block"
          />
        </div>

        {/* Subtítulo */}
        <motion.div
          initial={{ opacity: 0, y: 30 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.8, delay: 1.0, ease: EASE }}
          className="mt-8 sm:mt-12 max-w-md"
        >
          <p className="text-base sm:text-lg md:text-xl text-white/80 font-medium leading-relaxed max-w-prose text-balance">
            La magia del oriente boliviano.
          </p>
          <p className="text-sm text-white/60 mt-2 max-w-prose text-balance">
            Tu guía funciona sin internet.
          </p>
        </motion.div>

        {/* Tags de navegación — pill-shaped */}
        <motion.div
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.6, delay: 1.3, ease: EASE }}
          className="mt-10 sm:mt-14 flex flex-wrap gap-3"
        >
          {[
            { label: 'Atractivos', href: '/atractivos' },
            { label: 'Servicios', href: '/servicios' },
            { label: 'Mapa', href: '/mapa' },
          ].map(({ label, href }, i) => (
            <motion.div
              key={label}
              initial={{ opacity: 0, y: 12 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.4, delay: 1.4 + i * 0.1, ease: EASE }}
            >
              <Link
                href={href}
                className="inline-block px-6 py-3 rounded-full border border-white/12 text-white/60 text-sm font-bold
                  hover:bg-white hover:text-black hover:border-white
                  focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-emerald-400 focus-visible:ring-offset-2 focus-visible:ring-offset-black
                  transition-all duration-300 active:scale-95"
              >
                {label}
              </Link>
            </motion.div>
          ))}
        </motion.div>
      </motion.div>

      {/* Gradiente inferior de transición */}
      <div className="absolute bottom-0 left-0 right-0 h-[30vh] bg-gradient-to-t from-black to-transparent z-[8] pointer-events-none" />

      {/* Scroll indicator */}
      <motion.div
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        transition={{ delay: 2.2, duration: 0.6 }}
        className="absolute bottom-10 left-1/2 -translate-x-1/2 z-20 flex flex-col items-center gap-2"
      >
        <span className="text-[9px] text-white/25 font-black uppercase tracking-[0.3em]">
          Scroll
        </span>
        <motion.div
          animate={{ y: [0, 8, 0] }}
          transition={{ duration: 2.5, repeat: Infinity, ease: 'easeInOut' }}
        >
          <ChevronDown className="w-4 h-4 text-white/25" />
        </motion.div>
      </motion.div>
    </section>
  );
}
