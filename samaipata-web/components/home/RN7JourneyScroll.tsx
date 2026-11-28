'use client';

import { useRef, useEffect, useState } from 'react';
import { useRoadStatus } from '@/hooks/useRoadStatus';
import { MapPin, Navigation, Mountain } from 'lucide-react';

const WAYPOINTS = [
  { name: 'Santa Cruz', alt: '400m', x: 12, y: 88, labelX: 18, labelY: 86 },
  { name: 'La Guardia', alt: '450m', x: 25, y: 76, labelX: 31, labelY: 74 },
  { name: 'El Torno', alt: '520m', x: 38, y: 64, labelX: 44, labelY: 62 },
  { name: 'La Angostura', alt: '700m', x: 47, y: 52, labelX: 53, labelY: 50 },
  { name: 'Bermejo', alt: '980m', x: 58, y: 38, labelX: 64, labelY: 36 },
  { name: 'Las Cuevas', alt: '1,350m', x: 70, y: 24, labelX: 76, labelY: 22 },
  { name: 'Samaipata', alt: '1,650m', x: 85, y: 10, labelX: 76, labelY: 8 },
];

const SVG_PATH = [
  'M',
  WAYPOINTS[0].x, WAYPOINTS[0].y,
  'C',
  18, 85,
  20, 80,
  WAYPOINTS[1].x, WAYPOINTS[1].y,
  'C',
  29, 72,
  33, 68,
  WAYPOINTS[2].x, WAYPOINTS[2].y,
  'C',
  42, 60,
  44, 56,
  WAYPOINTS[3].x, WAYPOINTS[3].y,
  'C',
  50, 48,
  53, 44,
  WAYPOINTS[4].x, WAYPOINTS[4].y,
  'C',
  62, 34,
  65, 28,
  WAYPOINTS[5].x, WAYPOINTS[5].y,
  'C',
  73, 20,
  78, 15,
  WAYPOINTS[6].x, WAYPOINTS[6].y,
].join(' ');

export function RN7JourneyScroll() {
  const containerRef = useRef<HTMLDivElement>(null);
  const pathRef = useRef<SVGPathElement>(null);
  const dotRef = useRef<HTMLDivElement>(null);
  const timelineRef = useRef<gsap.core.Timeline | null>(null);
  const [mounted, setMounted] = useState(false);
  const [reducedMotion, setReducedMotion] = useState(false);

  const { isCaution, isClosed } = useRoadStatus();

  useEffect(() => {
    setMounted(true);
    setReducedMotion(window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  }, []);

  useEffect(() => {
    if (!mounted || reducedMotion) return;

    let gsap: typeof import('gsap').gsap;
    let ScrollTrigger: typeof import('gsap/ScrollTrigger').ScrollTrigger;

    const init = async () => {
      const gsapCore = await import('gsap');
      const { ScrollTrigger: ST } = await import('gsap/ScrollTrigger');
      const { MotionPathPlugin } = await import('gsap/MotionPathPlugin');

      gsap = gsapCore.gsap;
      ScrollTrigger = ST;

      gsap.registerPlugin(ScrollTrigger, MotionPathPlugin);

      if (!pathRef.current || !containerRef.current) return;

      const pathEl = pathRef.current;
      const pathLength = pathEl.getTotalLength();

      gsap.set(pathEl, {
        strokeDasharray: pathLength,
        strokeDashoffset: pathLength,
      });

      const tl = gsap.timeline({
        scrollTrigger: {
          trigger: containerRef.current,
          start: 'top center',
          end: 'bottom center',
          scrub: 1.5,
          pin: true,
          anticipatePin: 1,
          invalidateOnRefresh: true,
        },
        defaults: { ease: 'power1.inOut' },
      });

      tl.to(pathEl, {
        strokeDashoffset: 0,
        duration: 1,
      }, 0);

      if (dotRef.current) {
        tl.to(dotRef.current, {
          motionPath: {
            path: pathEl,
            align: pathEl,
            alignOrigin: [0.5, 0.5],
            autoRotate: true,
          },
          duration: 1,
        }, 0);
      }

      WAYPOINTS.forEach((_, i) => {
        const el = document.querySelector(`[data-wp="${i}"]`);
        const cardEl = document.querySelector(`[data-wp-card="${i}"]`);
        if (el) {
          tl.fromTo(el, { opacity: 0, scale: 0.5 }, { opacity: 1, scale: 1, duration: 0.15 }, i / (WAYPOINTS.length - 1) * 0.85);
        }
        if (cardEl) {
          const fromDir = i < 3 ? { x: -40, opacity: 0 } : { x: 40, opacity: 0 };
          tl.fromTo(cardEl, fromDir, { x: 0, opacity: 1, duration: 0.2 }, Math.max(0, i / (WAYPOINTS.length - 1) * 0.85 - 0.05));
        }
      });

      const statusDot = document.querySelector('[data-road-status-dot]');
      if (statusDot) {
        tl.fromTo(statusDot, { scale: 0.6, opacity: 0 }, { scale: 1, opacity: 1, duration: 0.3 }, 0.9);
      }

      timelineRef.current = tl;
    };

    init();

    return () => {
      if (timelineRef.current) {
        timelineRef.current.kill();
        timelineRef.current = null;
      }
      ScrollTrigger?.getAll().forEach(st => st.kill());
    };
  }, [mounted, reducedMotion]);

  const roadColor = isClosed
    ? 'var(--color-road-closed)'
    : isCaution
      ? 'var(--color-road-caution)'
      : 'var(--color-road-open)';

  const roadHexColor = isClosed
    ? 'hsl(0 84% 60%)'
    : isCaution
      ? 'hsl(38 95% 59%)'
      : 'hsl(142 71% 45%)';

  if (!mounted) {
    return <div className="h-[80vh] bg-black" />;
  }

  return (
    <section
      ref={containerRef}
      className="relative w-full h-screen overflow-hidden"
      style={{ backgroundColor: 'var(--color-samaipata-black)' }}
    >
      {/* Ambient gradient glow — color shifts with road status */}
      <div
        className="absolute inset-0 opacity-20 transition-colors duration-700"
        style={{
          background: `radial-gradient(ellipse 80% 60% at 50% 40%, ${roadHexColor}, transparent 70%)`,
        }}
      />

      {/* Decorative terrain silhouettes */}
      <svg
        className="absolute bottom-0 left-0 w-full pointer-events-none opacity-[0.04]"
        viewBox="0 0 1200 200"
        preserveAspectRatio="none"
        style={{ height: '30vh' }}
      >
        <path d="M0 200 L100 120 L200 160 L350 80 L500 140 L650 60 L800 130 L950 50 L1100 100 L1200 70 L1200 200 Z" fill="white" />
        <path d="M0 200 L80 150 L180 180 L300 110 L450 160 L600 90 L750 145 L900 75 L1050 120 L1200 90 L1200 200 Z" fill="white" className="opacity-50" />
      </svg>

      <div className="relative z-10 w-full h-full flex flex-col lg:flex-row items-center justify-center px-6 lg:px-16">

        {/* ── SVG Route — left/top area ── */}
        <div className="relative w-full lg:w-3/5 h-[55vh] lg:h-full flex items-center justify-center">
          <svg
            viewBox="0 0 100 100"
            className="w-full h-full max-w-[420px] lg:max-w-[500px]"
            preserveAspectRatio="xMidYMid meet"
          >
            {/* Grid lines — subtle */}
            <defs>
              <pattern id="grid" width="10" height="10" patternUnits="userSpaceOnUse">
                <path d="M 10 0 L 0 0 0 10" fill="none" stroke="white" strokeOpacity={0.03} strokeWidth="0.3" />
              </pattern>
            </defs>
            <rect width="100" height="100" fill="url(#grid)" />

            {/* Elevation reference lines */}
            <line x1="0" y1="25" x2="100" y2="25" stroke="white" strokeOpacity={0.04} strokeWidth="0.3" strokeDasharray="1,3" />
            <line x1="0" y1="50" x2="100" y2="50" stroke="white" strokeOpacity={0.04} strokeWidth="0.3" strokeDasharray="1,3" />
            <line x1="0" y1="75" x2="100" y2="75" stroke="white" strokeOpacity={0.04} strokeWidth="0.3" strokeDasharray="1,3" />

            {/* Altitude labels */}
            <text x="2" y="27" fill="white" fillOpacity={0.12} fontSize="2.5" fontFamily="var(--font-mono)">1,650m</text>
            <text x="2" y="52" fill="white" fillOpacity={0.12} fontSize="2.5" fontFamily="var(--font-mono)">~1,000m</text>
            <text x="2" y="77" fill="white" fillOpacity={0.12} fontSize="2.5" fontFamily="var(--font-mono)">400m</text>

            {/* RN7 Road path */}
            <path
              ref={pathRef}
              d={SVG_PATH}
              fill="none"
              stroke={roadColor}
              strokeWidth="1.2"
              strokeLinecap="round"
              strokeLinejoin="round"
              className="transition-colors duration-700"
              style={reducedMotion ? { strokeDasharray: 'none', strokeDashoffset: 0 } : undefined}
            />

            {/* Neon glow beneath the road */}
            <path
              d={SVG_PATH}
              fill="none"
              stroke={roadColor}
              strokeWidth="3"
              strokeLinecap="round"
              strokeLinejoin="round"
              opacity={0.2}
              className="transition-colors duration-700"
              style={{ filter: 'blur(3px)', ...(reducedMotion ? { strokeDasharray: 'none', strokeDashoffset: 0 } : {}) }}
            />

            {/* Waypoint dots */}
            {WAYPOINTS.map((wp, i) => (
              <g key={wp.name} data-wp={i} style={reducedMotion ? { opacity: 1 } : { opacity: 0 }}>
                <circle
                  cx={wp.x}
                  cy={wp.y}
                  r="1.2"
                  fill={roadColor}
                  className="transition-colors duration-700"
                />
                {i > 0 && i < WAYPOINTS.length - 1 && (
                  <text
                    x={wp.labelX}
                    y={wp.labelY}
                    fill="white"
                    fillOpacity={0.3}
                    fontSize="2.2"
                    fontFamily="var(--font-mono)"
                    fontWeight="500"
                  >
                    {wp.name}
                  </text>
                )}
                {/* Altitude tag */}
                <text
                  x={wp.labelX}
                  y={wp.labelY + 3.5}
                  fill="white"
                  fillOpacity={0.12}
                  fontSize="1.8"
                  fontFamily="var(--font-mono)"
                >
                  {wp.alt}
                </text>
              </g>
            ))}

            {/* Destination marker */}
            <g transform={`translate(${WAYPOINTS[6].x - 4}, ${WAYPOINTS[6].y - 5})`}>
              <circle cx="0" cy="4" r="1.5" fill={roadColor} className="transition-colors duration-700" />
              <polygon points="0,0 -3,4 3,4" fill={roadColor} className="transition-colors duration-700" />
            </g>
          </svg>

          {/* Animated traveling dot (MotionPathPlugin) */}
          {!reducedMotion && (
            <div
              ref={dotRef}
              className="absolute w-3 h-3 rounded-full pointer-events-none z-20"
              style={{
                backgroundColor: roadColor,
                boxShadow: `0 0 12px 4px ${roadHexColor}`,
                opacity: 0,
              }}
            />
          )}
        </div>

        {/* ── Info cards panel — right/bottom area ── */}
        <div className="relative w-full lg:w-2/5 h-[45vh] lg:h-full flex flex-col items-center justify-center gap-4 lg:gap-6 px-4">

          {/* Card 0: Santa Cruz (start) */}
          <div
            data-wp-card="0"
            className="glass-premium rounded-2xl px-5 py-3 w-full max-w-xs self-start lg:self-auto"
            style={reducedMotion ? { opacity: 1, transform: 'none' } : { opacity: 0, transform: 'translateX(-40px)' }}
          >
            <div className="flex items-center gap-2 mb-1">
              <Navigation className="w-3.5 h-3.5" style={{ color: 'var(--color-samaipata-primary)' }} />
              <span className="text-[10px] font-black uppercase tracking-widest" style={{ color: 'var(--color-samaipata-primary)' }}>
                Inicio
              </span>
            </div>
            <p className="text-sm font-bold text-white/90">Santa Cruz de la Sierra</p>
            <p className="text-[11px] text-white/40 font-mono">Altitud 400m · Km 0</p>
          </div>

          {/* Card 3: La Angostura (midpoint) */}
          <div
            data-wp-card="3"
            className="glass-premium rounded-2xl px-5 py-3 w-full max-w-xs self-end lg:self-auto"
            style={reducedMotion ? { opacity: 1, transform: 'none' } : { opacity: 0, transform: 'translateX(40px)' }}
          >
            <div className="flex items-center gap-2 mb-1">
              <Mountain className="w-3.5 h-3.5" style={{ color: 'var(--color-neon-amber)' }} />
              <span className="text-[10px] font-black uppercase tracking-widest" style={{ color: 'var(--color-neon-amber)' }}>
                Ascenso
              </span>
            </div>
            <p className="text-sm font-bold text-white/90">La Angostura</p>
            <p className="text-[11px] text-white/40 font-mono">700m · Curvas y miradores</p>
          </div>

          {/* Card 6: Samaipata (destination) */}
          <div
            data-wp-card="6"
            className="glass-premium rounded-2xl px-5 py-3 w-full max-w-xs self-center lg:self-auto"
            style={{ ...(reducedMotion ? { opacity: 1, transform: 'none' } : { opacity: 0, transform: 'translateX(40px)' }) }}
          >
            <div className="flex items-center gap-2 mb-1">
              <MapPin className="w-3.5 h-3.5" style={{ color: 'var(--color-samaipata-primary)' }} />
              <span className="text-[10px] font-black uppercase tracking-widest" style={{ color: 'var(--color-samaipata-primary)' }}>
                Destino
              </span>
            </div>
            <p className="text-sm font-bold text-white/90">Samaipata</p>
            <p className="text-[11px] text-white/40 font-mono">1,650m · ~120 km de SC</p>
          </div>

          {/* Road status badge (appears near the end) */}
          <div
            data-road-status-dot
            className="glass-premium rounded-full px-4 py-2 flex items-center gap-2.5 self-center mt-2"
            style={reducedMotion ? { opacity: 1 } : { opacity: 0 }}
          >
            <span
              className="w-2 h-2 rounded-full animate-pulse transition-colors duration-700"
              style={{ backgroundColor: roadColor }}
            />
            <span className="text-[11px] font-bold text-white/70 tracking-wide">
              {isClosed ? 'Ruta Cerrada' : isCaution ? 'Precaución' : 'Ruta Abierta'}
            </span>
          </div>
        </div>
      </div>

      {/* Scroll indicator — bottom center */}
      {!reducedMotion && (
        <div className="absolute bottom-8 left-1/2 -translate-x-1/2 z-20 flex flex-col items-center gap-2">
          <span className="text-[10px] font-black uppercase tracking-[0.3em] text-white/20">
            Desplázate
          </span>
          <div className="w-4 h-7 rounded-full border border-white/15 flex justify-center pt-1.5">
            <div className="w-1 h-1.5 rounded-full bg-white/30 animate-bounce" />
          </div>
        </div>
      )}


    </section>
  );
}
