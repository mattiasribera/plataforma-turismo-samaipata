'use client';

import dynamic from 'next/dynamic';

import { AtractivoTuristico, ServicioTuristico } from '@/types';
import { HeroSection } from '@/components/shared/HeroSection';
const MiniMap = dynamic(() => import('@/components/shared/MiniMap').then(m => m.MiniMap), {
  ssr: false,
  loading: () => <div className="w-full h-full bg-[#f4f1ea] animate-pulse" />
});
import ClimaWidget from '@/components/catalog/ClimaWidget';
import { ArrowRight, Sparkles } from 'lucide-react';
import { ShimmerButton } from '@/components/ui/ShimmerButton';
import SafeImage from '@/components/ui/SafeImage';
import { Link } from '@/src/i18n/navigation';
import { motion, useInView } from 'framer-motion';
import { useRef, memo } from 'react';
import { EASE } from '@/lib/utils';
import { ATRACTIVO_IMAGES, SERVICIO_IMAGES, FALLBACK_ATRACTIVOS } from '@/lib/fallback-data';


// ── Ventana Inmersiva (Atractivos) ──────────────────────────
function AsymetricCard({
  atractivo,
  image,
  index,
  size = 'normal',
}: {
  atractivo: AtractivoTuristico;
  image: string;
  index: number;
  size?: 'hero' | 'normal' | 'small';
}) {
  const ref = useRef<HTMLDivElement>(null);
  const isInView = useInView(ref, { once: true, margin: '-50px' });
  const isHero = size === 'hero';

  return (
    <motion.div
      ref={ref}
      initial={{ opacity: 0, y: 60 }}
      animate={isInView ? { opacity: 1, y: 0 } : {}}
      transition={{ duration: 0.8, delay: index * 0.12, ease: EASE }}
      className={`group relative overflow-hidden rounded-3xl cursor-pointer shadow-2xl ${
        isHero ? 'md:col-span-2 md:row-span-2' : ''
      } aspect-[4/5]`}
    >
      <SafeImage
        src={atractivo.imagenUrl || image}
        alt={atractivo.nombre}
        fill
        className="object-cover transition-transform duration-700 group-hover:scale-105"
        sizes={isHero ? '(max-width: 768px) 100vw, 66vw' : '33vw'}
      />

      {/* Gradient protector — desde stone-950 */}
      <div className="absolute inset-0 bg-gradient-to-t from-stone-950 via-stone-950/50 to-transparent" />

      {/* Contenido anclado abajo */}
      <div className="absolute bottom-0 w-full p-6">
        {atractivo.categoria && (
          <span className="inline-block text-[10px] font-black uppercase tracking-widest text-white/50 mb-1.5">
            {atractivo.categoria.nombre}
          </span>
        )}
        <h3 className="font-display text-2xl font-bold text-white tracking-tight leading-tight">
          {atractivo.nombre}
        </h3>
        {/* Descripción visible solo en hero */}
        {isHero && atractivo.descripcion && (
          <p className="text-sm text-white/40 mt-2 max-w-md leading-relaxed hidden md:block">
            {atractivo.descripcion}
          </p>
        )}
        {/* Explorar CTA */}
        <div
          className={`flex items-center gap-2 mt-3 ${
            isHero
              ? 'opacity-100'
              : 'opacity-0 group-hover:opacity-100 transition-opacity duration-300'
          }`}
        >
          <span className="text-xs font-bold text-emerald-400/80">
            Explorar
          </span>
          <ArrowRight className="w-3.5 h-3.5 text-emerald-400/80 group-hover:translate-x-1 transition-transform" />
        </div>
      </div>
    </motion.div>
  );
}

// ── Zig-Zag card de hospitalidad ──────────────────────────
function HospitalityZigZag({
  title,
  description,
  cta,
  href,
  image,
  index,
  reversed = false,
}: {
  title: string;
  description: string;
  cta: string;
  href: string;
  image: string;
  index: number;
  reversed?: boolean;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const isInView = useInView(ref, { once: true, margin: '-80px' });

  return (
    <motion.div
      ref={ref}
      initial={{ opacity: 0, y: 60 }}
      animate={isInView ? { opacity: 1, y: 0 } : {}}
      transition={{ duration: 0.8, delay: index * 0.15, ease: EASE }}
      className={`flex flex-col gap-8 items-center ${
        reversed ? 'md:flex-row-reverse' : 'md:flex-row'
      } md:gap-12 lg:gap-16`}
    >
      {/* Imagen — proporción editorial */}
      <div className="relative w-full md:w-1/2 aspect-[4/3] rounded-2xl sm:rounded-3xl overflow-hidden group">
        <SafeImage
          src={image}
          alt={title}
          fill
          className="object-cover transition-transform duration-700 group-hover:scale-105"
          sizes="(max-width: 768px) 100vw, 50vw"
        />
        {/* Subtle overlay sutil para profundidad */}
        <div className="absolute inset-0 bg-gradient-to-t from-black/20 to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-500" />
      </div>

      {/* Texto — editorial */}
      <div className="w-full md:w-1/2 flex flex-col justify-center">
        <h3 className="text-2xl sm:text-3xl md:text-4xl font-display font-black tracking-tight leading-[1.1] text-samaipata-light-on-surface">
          {title}
        </h3>
          <p className="mt-4 text-base sm:text-lg max-w-md leading-relaxed text-black/45">
          {description}
        </p>
        <Link
          href={href}
          className="inline-flex items-center gap-2 mt-6 text-sm font-bold text-black/70 transition-colors group/link"
        >
          {cta}
          <ArrowRight className="w-4 h-4 group-hover/link:translate-x-1.5 transition-transform" />
        </Link>
      </div>
    </motion.div>
  );
}

// ════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL — HomeClient
// ════════════════════════════════════════════════════════════
interface HomeClientProps {
  atractivos: AtractivoTuristico[];
  servicios: ServicioTuristico[];
  heroImage1?: string;
  heroImage2?: string;
  heroImage3?: string;
  children?: React.ReactNode;
}

const HomeClient = memo(function HomeClient({
  atractivos,
  servicios,
  heroImage1,
  heroImage2,
  heroImage3,
  children,
}: HomeClientProps) {
  const atractivosToShow =
    atractivos.length > 0 ? atractivos.slice(0, 6) : [];

  const items =
    atractivosToShow.length > 0
      ? atractivosToShow
      : FALLBACK_ATRACTIVOS;

  // ── Datos de hospitalidad (zig-zag) ──
  const hospitalityItems = [
    {
      title: 'Eco Lodges inmersos en la bruma.',
      description:
        'Despierta con la vista de los valles andinos. Arquitectura sostenible que se funde con el paisaje, ofreciendo confort sin sacrificar la esencia salvaje del entorno.',
      cta: 'Ver alojamientos',
      href: '/servicios?subcategoria=Hospedaje',
    },
    {
      title: 'Fusión de la tierra y el autor.',
      description:
        'La gastronomía samaipateña es un viaje sensorial. Desde ingredientes orgánicos recolectados en el día hasta técnicas internacionales que elevan el sabor local.',
      cta: 'Explorar carta',
      href: '/servicios?subcategoria=Restaurante',
    },
    {
      title: 'Guías que narran la tierra.',
      description:
        'Nuestros expertos locales no solo conocen el camino, sino la historia de las civilizaciones pasadas y los secretos mejor guardados del Parque Amboró.',
      cta: 'Ver agencias de turismo',
      href: '/servicios?subcategoria=Tour',
    },
    {
      title: 'Transporte privado por la montaña.',
      description:
        'Conexiones privadas y seguras en vehículos de alta gama. Desde el aeropuerto directo a la serenidad de tu lodge con la mayor comodidad.',
      cta: 'Reservar traslado',
      href: '/servicios?subcategoria=Transporte',
    },
  ];

  return (
    <div className="overflow-x-hidden bg-samaipata-black text-samaipata-white">
      {/* ═══ HERO — OLED black, tipografía masiva ═══ */}
      <HeroSection heroImage1={heroImage1} heroImage2={heroImage2} heroImage3={heroImage3} />

      {/* ═══ CLIMA WIDGET — Flotante sobre el hero ═══ */}
      <section className="relative z-20 -mt-24 md:-mt-32 max-w-5xl mx-auto px-5 sm:px-8">
        <ClimaWidget />
      </section>

      {/* ═══ ATRACTIVOS — Bento Grid asimétrico ═══ */}
      <section className="pt-40 md:pt-48 pb-24 md:pb-36 lg:pb-48 bg-stone-950 bg-[radial-gradient(ellipse_at_center,_var(--tw-gradient-stops))] from-stone-800/30 via-stone-950 to-stone-950">
        <div className="max-w-[1400px] mx-auto px-5 sm:px-8 md:px-12">
          {/* Header editorial */}
          <div className="flex flex-col md:flex-row md:items-end md:justify-between gap-6 mb-16 md:mb-24">
            <div>
              <motion.div
                initial={{ opacity: 0, x: -20 }}
                whileInView={{ opacity: 1, x: 0 }}
                viewport={{ once: true }}
                transition={{ duration: 0.6, ease: EASE }}
                className="flex items-center gap-2 mb-4"
              >
                <Sparkles className="w-4 h-4 text-neon-emerald" />
                <span className="text-[10px] sm:text-xs font-black uppercase tracking-[0.3em] text-neon-emerald">
                  Imperdibles
                </span>
              </motion.div>
              <motion.h2
                initial={{ opacity: 0, y: 50 }}
                whileInView={{ opacity: 1, y: 0 }}
                viewport={{ once: true, margin: '-50px' }}
                transition={{ duration: 0.9, ease: EASE }}
            className="font-display font-black tracking-tight leading-[0.92] text-4xl md:text-5xl lg:text-6xl text-samaipata-white"
            style={{ letterSpacing: '-0.02em' }}
              >
                Atractivos
                <span style={{ color: 'var(--color-neon-emerald)' }}>.</span>
              </motion.h2>
            </div>
            <motion.div
              initial={{ opacity: 0 }}
              whileInView={{ opacity: 1 }}
              viewport={{ once: true }}
              transition={{ duration: 0.6, delay: 0.4 }}
            >
              <Link
                href="/atractivos"
                className="inline-flex items-center gap-3 px-7 py-3.5 rounded-full border border-white/10 text-white/60 text-sm font-bold
                  hover:bg-white hover:text-black transition-all duration-300 active:scale-95"
              >
                Ver todos <ArrowRight className="w-4 h-4" />
              </Link>
            </motion.div>
          </div>

          {/* ═══ Grid asimétrico: Fila 1 ═══ */}
          {/* Hero card (2col×2row) + columna derecha con 2 cards apiladas */}
          <div className="grid grid-cols-1 md:grid-cols-3 auto-rows-[minmax(240px,auto)] gap-4 md:gap-5">
            {items[0] && (
              <AsymetricCard
                atractivo={items[0]}
                image={ATRACTIVO_IMAGES[0]}
                index={0}
                size="hero"
              />
            )}
            <div className="flex flex-col gap-4 md:gap-5">
              {items[1] && (
                <AsymetricCard
                  atractivo={items[1]}
                  image={ATRACTIVO_IMAGES[1]}
                  index={1}
                  size="normal"
                />
              )}
              {items[2] && (
                <AsymetricCard
                  atractivo={items[2]}
                  image={ATRACTIVO_IMAGES[2]}
                  index={2}
                  size="small"
                />
              )}
            </div>
          </div>

          {/* ═══ Grid asimétrico: Fila 2 — con offset horizontal 5% ═══ */}
          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4 md:gap-5 mt-4 md:mt-5 md:pl-[5%]">
            {items[3] && (
              <AsymetricCard
                atractivo={items[3]}
                image={ATRACTIVO_IMAGES[3]}
                index={3}
                size="small"
              />
            )}
            {items[4] && (
              <AsymetricCard
                atractivo={items[4]}
                image={ATRACTIVO_IMAGES[4]}
                index={4}
                size="normal"
              />
            )}
            {items[5] && (
              <AsymetricCard
                atractivo={items[5]}
                image={ATRACTIVO_IMAGES[5]}
                index={5}
                size="small"
              />
            )}
          </div>
        </div>
      </section>

      {/* ═══ MAPA TEASER — Utilidad B2G, datos en tiempo real ═══ */}
      <section className="py-24 md:py-36 lg:py-48 bg-white">
        <div className="max-w-6xl mx-auto px-5 sm:px-8 md:px-12">
          <div className="flex flex-col lg:flex-row gap-12 lg:gap-16 items-center">
            {/* MiniMapa — MapLibre con marcadores */}
            <div className="w-full lg:w-3/5 aspect-[4/3] rounded-2xl overflow-hidden shadow-2xl border border-stone-200 relative">
              <MiniMap />
            </div>

            {/* Texto editorial — lado derecho */}
            <div className="w-full lg:w-2/5">
              <div className="flex items-center gap-2 mb-5">
                <svg className="w-4 h-4 text-emerald-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M9 20l-5.447-2.724A1 1 0 013 16.382V5.618a1 1 0 011.447-.894L9 7m0 13l6-3m-6 3V7m6 10l4.553 2.276A1 1 0 0021 18.382V7.618a1 1 0 00-.553-.894L15 4m0 13V4m0 0L9 7" />
                </svg>
                <span className="text-[10px] font-black uppercase tracking-[0.3em] text-stone-400">
                  Datos en Tiempo Real
                </span>
              </div>
              <h2 className="font-display text-3xl md:text-4xl font-black tracking-tight leading-[1.1] text-stone-900">
                Explora Samaipata con datos municipales <span className="italic text-emerald-600">en vivo</span>
              </h2>
              <p className="mt-4 text-base text-stone-500 leading-relaxed max-w-md">
                Estado de la RN7 minuto a minuto, alertas viales oficiales, clima actualizado
                y geolocalización precisa de cada atractivo y servicio turístico.
              </p>
              <Link
                href="/mapa"
                className="inline-flex items-center gap-2 mt-8 text-sm font-bold text-emerald-600 hover:text-emerald-500 transition-colors group"
              >
                Abrir Mapa Interactivo
                <ArrowRight className="w-4 h-4 group-hover:translate-x-1 transition-transform" />
              </Link>
            </div>
          </div>
        </div>
      </section>

      {/* ═══ HOSPITALIDAD — bg-white, layout zig-zag editorial ═══ */}
      <section className="py-24 md:py-36 lg:py-48 bg-samaipata-white">
        <div className="max-w-6xl mx-auto px-5 sm:px-8 md:px-12">
          {/* Header */}
          <motion.h2
            initial={{ opacity: 0, y: 50 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true, margin: '-100px' }}
            transition={{ duration: 0.9, ease: EASE }}
            className="font-display font-black tracking-tight leading-[0.92] mb-4 text-3xl md:text-4xl lg:text-5xl text-samaipata-light-on-surface"
            style={{ letterSpacing: '-0.02em' }}
          >
            Hospitalidad
            <br />
            <span style={{ color: 'var(--color-samaipata-secondary-fixed-dim)' }}>Samaipateña</span>
          </motion.h2>
          <motion.p
            initial={{ opacity: 0, y: 20 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true }}
            transition={{ duration: 0.7, delay: 0.15, ease: EASE }}
            className="text-base sm:text-lg md:text-xl max-w-xl leading-relaxed mb-16 md:mb-24"
            style={{ color: 'rgba(0,0,0,0.3)' }}
          >
            Experiencias diseñadas para el alma inquieta.
          </motion.p>

          {/* Zig-zag layout: imagen-texto alternando */}
          <div className="flex flex-col gap-16 md:gap-24 lg:gap-32">
            {hospitalityItems.map((item, i) => (
              <HospitalityZigZag
                key={i}
                title={item.title}
                description={item.description}
                cta={item.cta}
                href={item.href}
                image={
                  servicios[i]?.imagenPrincipal || SERVICIO_IMAGES[i] || SERVICIO_IMAGES[0]
                }
                index={i}
                reversed={i % 2 !== 0}
              />
            ))}
          </div>
        </div>
      </section>

      {/* BentoGrid existente (slot) */}
      {children}

      {/* ═══ CTA FINAL — bg-black OLED ═══ */}
      <section className="py-24 md:py-36 lg:py-48 bg-samaipata-black">
        <div className="max-w-4xl mx-auto px-6 md:px-12 text-center">
          <motion.h2
            initial={{ opacity: 0, y: 50 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true, margin: '-100px' }}
            transition={{ duration: 1, ease: EASE }}
            className="font-display font-black tracking-tight leading-[0.92] text-hero-display text-samaipata-white"
            style={{ letterSpacing: '-0.02em' }}
          >
            ¿Listo para
            <br />
            <span className="text-transparent bg-clip-text bg-gradient-to-r from-neon-emerald to-[#20b2aa]">
              descubrir?
            </span>
          </motion.h2>
          <motion.div
            initial={{ opacity: 0, y: 20 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true }}
            transition={{ duration: 0.5, delay: 0.3 }}
            className="mt-12 md:mt-16"
          >
            <ShimmerButton
              href="/atractivos"
            >
              Empezar Ruta <ArrowRight className="w-5 h-5 group-hover:translate-x-1 transition-transform" />
            </ShimmerButton>
          </motion.div>
        </div>
      </section>
    </div>
  );
});

export { HomeClient };
