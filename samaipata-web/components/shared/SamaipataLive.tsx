'use client';

/**
 * SamaipataLive — Widget de clima animado para el Hero
 * Sol SVG rotatorio + nubes flotantes con CSS animations
 * Datos representativos (hardcoded) — no depende de APIs externas
 * Creado con el skill asset-creator
 */

import { Wind, Thermometer } from 'lucide-react';

interface WeatherData {
  temp: number;
  condition: 'sunny' | 'partly-cloudy' | 'cloudy';
  humidity: number;
  wind: number;
  location: string;
}

const SAMAIPATA_WEATHER: WeatherData = {
  temp: 21,
  condition: 'partly-cloudy',
  humidity: 62,
  wind: 12,
  location: 'Samaipata, SCZ',
};

function AnimatedSun() {
  return (
    <svg
      viewBox="0 0 60 60"
      xmlns="http://www.w3.org/2000/svg"
      className="w-10 h-10"
      aria-label="Sol animado"
    >
      <defs>
        <radialGradient id="sun-glow" cx="50%" cy="50%" r="50%">
          <stop offset="0%" stopColor="#FCD34D" />
          <stop offset="60%" stopColor="#F59E0B" />
          <stop offset="100%" stopColor="#D97706" stopOpacity="0" />
        </radialGradient>
      </defs>
      {/* Halo exterior pulsante */}
      <circle cx="30" cy="30" r="28" fill="url(#sun-glow)" opacity="0.3">
        <animate attributeName="r" values="26;30;26" dur="3s" repeatCount="indefinite" />
        <animate attributeName="opacity" values="0.2;0.4;0.2" dur="3s" repeatCount="indefinite" />
      </circle>
      {/* Rayos giratorios */}
      <g>
        <animateTransform
          attributeName="transform"
          type="rotate"
          from="0 30 30"
          to="360 30 30"
          dur="18s"
          repeatCount="indefinite"
        />
        {/* 8 rayos del sol */}
        {[0, 45, 90, 135, 180, 225, 270, 315].map((angle) => (
          <line
            key={angle}
            x1="30"
            y1="5"
            x2="30"
            y2="12"
            stroke="#FCD34D"
            strokeWidth="2.5"
            strokeLinecap="round"
            transform={`rotate(${angle} 30 30)`}
          />
        ))}
      </g>
      {/* Disco solar */}
      <circle cx="30" cy="30" r="12" fill="#FCD34D" />
      <circle cx="30" cy="30" r="9" fill="#FDE68A" />
    </svg>
  );
}

function FloatingCloud({ delay = '0s', scale = 1, top = '10%', opacity = 0.85 }) {
  return (
    <svg
      viewBox="0 0 80 40"
      xmlns="http://www.w3.org/2000/svg"
      className="absolute"
      style={{
        width: `${50 * scale}px`,
        top,
        right: '-10px',
        opacity,
        animation: `cloud-float 6s ease-in-out ${delay} infinite`,
      }}
      aria-hidden="true"
    >
      <defs>
        <filter id="cloud-shadow">
          <feDropShadow dx="0" dy="2" stdDeviation="2" floodOpacity="0.15" />
        </filter>
      </defs>
      <g filter="url(#cloud-shadow)">
        <circle cx="25" cy="25" r="15" fill="white" />
        <circle cx="40" cy="20" r="18" fill="white" />
        <circle cx="58" cy="25" r="13" fill="white" />
        <rect x="12" y="25" width="58" height="15" fill="white" rx="4" />
      </g>
    </svg>
  );
}

export default function SamaipataLive() {
  const w = SAMAIPATA_WEATHER;

  return (
    <>
      {/* Inject cloud animation keyframes */}
      <style>{`
        @keyframes cloud-float {
          0%, 100% { transform: translateX(0px) translateY(0px); }
          33% { transform: translateX(-6px) translateY(-3px); }
          66% { transform: translateX(4px) translateY(-5px); }
        }
      `}</style>

      <div className="inline-flex items-center gap-3 px-4 py-2.5 bg-white/15 backdrop-blur-xl border border-white/25 rounded-2xl text-white shadow-lg">
        {/* Icono animado */}
        <div className="relative w-12 h-12 flex-shrink-0">
          <AnimatedSun />
          {w.condition !== 'sunny' && (
            <div className="absolute inset-0">
              <FloatingCloud delay="0s" scale={0.7} top="20%" opacity={0.9} />
            </div>
          )}
        </div>

        {/* Datos */}
        <div className="flex flex-col leading-tight">
          <div className="flex items-baseline gap-1">
            <span className="text-3xl font-black tracking-tight">{w.temp}°</span>
            <span className="text-sm font-bold text-white/70">C</span>
          </div>
          <span className="text-[10px] font-bold uppercase tracking-widest text-white/60">
            {w.location}
          </span>
        </div>

        {/* Separador */}
        <div className="w-px h-8 bg-white/20 self-center" />

        {/* Detalles secundarios */}
        <div className="flex flex-col gap-1">
          <div className="flex items-center gap-1 text-[10px] font-bold text-white/70">
            <Thermometer className="w-3 h-3 text-amber-300" />
            <span>Humedad {w.humidity}%</span>
          </div>
          <div className="flex items-center gap-1 text-[10px] font-bold text-white/70">
            <Wind className="w-3 h-3 text-sky-300" />
            <span>Viento {w.wind} km/h</span>
          </div>
        </div>
      </div>
    </>
  );
}
