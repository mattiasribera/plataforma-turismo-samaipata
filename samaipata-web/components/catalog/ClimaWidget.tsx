'use client';

import { useState, useEffect } from 'react';
import { motion } from 'framer-motion';
import { Thermometer, Droplets, Wind, CloudRain } from 'lucide-react';

const API_URL = '/api';

interface ClimaActual {
  temperatura: number;
  condicion: string;
  descripcion: string;
  icono: string;
  probabilidadLluvia: number;
  viento: number;
  humedad: number;
  sensacionTermica: number;
  ultimaActualizacion: string;
  ciudad: string;
}

interface PronosticoDia {
  fecha: string;
  tempMin: number;
  tempMax: number;
  condicion: string;
  icono: string;
  probabilidadLluvia: number;
  diaSemana: string;
}

interface ClimaExtendido {
  actual: ClimaActual;
  pronostico3Dias: PronosticoDia[];
}

async function fetchClimaExtendido(): Promise<ClimaExtendido | null> {
  try {
    const response = await fetch(`${API_URL}/clima/extendido`, {
      next: { revalidate: 21600 },
    });
    if (!response.ok) return null;
    return response.json();
  } catch {
    return null;
  }
}

export default function ClimaWidget() {
  const [data, setData] = useState<ClimaExtendido | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchClimaExtendido()
      .then((res) => {
        if (res) setData(res);
      })
      .finally(() => setLoading(false));
  }, []);

  if (loading || !data) {
    return (
      <div className="relative overflow-hidden rounded-[2rem] bg-white/5 border border-white/10 p-8 md:p-10 animate-pulse">
        <div className="h-14 w-40 bg-white/10 rounded-xl mb-4" />
        <div className="h-5 w-24 bg-white/10 rounded-lg" />
      </div>
    );
  }

  const { actual, pronostico3Dias } = data;

  return (
    <motion.div
      initial={{ opacity: 0, y: 20 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.6 }}
      className="relative overflow-hidden rounded-[2rem] bg-stone-900/40 backdrop-blur-3xl shadow-2xl border border-white/10"
    >
      <div className="p-8 md:p-10 space-y-8">
        {/* Header */}
        <div className="flex items-center justify-between">
          <span className="text-[10px] font-black uppercase tracking-widest text-stone-300">
            Clima en Samaipata
          </span>
          <span className="text-[9px] text-stone-300">
            {actual.ciudad}
          </span>
        </div>

        {/* Temperatura Hero */}
        <div className="flex items-center gap-5">
          <span className="text-5xl md:text-6xl leading-none">{actual.icono}</span>
          <div>
            <p className="font-display text-6xl md:text-7xl font-black text-white tracking-tighter leading-none">
              {Math.round(actual.temperatura)}°C
            </p>
            <p className="text-sm font-medium uppercase tracking-widest text-stone-300 mt-1">
              {actual.condicion}
            </p>
          </div>
        </div>

        {/* Estadísticas — sin cajas, divide-x */}
        <div className="flex divide-x divide-white/10">
          <div className="flex-1 flex flex-col items-center gap-1.5">
            <Thermometer className="w-4 h-4 text-emerald-400" />
            <span className="text-[10px] font-bold uppercase text-stone-300">ST</span>
            <span className="text-sm font-black text-white">
              {Math.round(actual.sensacionTermica)}°
            </span>
          </div>
          <div className="flex-1 flex flex-col items-center gap-1.5">
            <Droplets className="w-4 h-4 text-emerald-400" />
            <span className="text-[10px] font-bold uppercase text-stone-300">Humedad</span>
            <span className="text-sm font-black text-white">
              {actual.humedad}%
            </span>
          </div>
          <div className="flex-1 flex flex-col items-center gap-1.5">
            <Wind className="w-4 h-4 text-emerald-400" />
            <span className="text-[10px] font-bold uppercase text-stone-300">Viento</span>
            <span className="text-sm font-black text-white">
              {actual.viento} km/h
            </span>
          </div>
        </div>

        {/* Pronóstico 3 días */}
        {pronostico3Dias.length > 0 && (
          <div className="border-t border-white/10 pt-6">
            <div className="flex justify-between">
              {pronostico3Dias.map((dia, i) => (
                <div key={i} className="flex flex-col items-center gap-2 flex-1">
                  <span className="text-xs font-bold text-white uppercase">
                    {dia.diaSemana.substring(0, 3)}
                  </span>
                  <span className="text-2xl leading-none">{dia.icono}</span>
                  <div className="flex items-center gap-1.5">
                    <span className="text-sm font-black text-white">
                      {Math.round(dia.tempMax)}°
                    </span>
                    <span className="text-xs font-bold text-stone-400">
                      {Math.round(dia.tempMin)}°
                    </span>
                  </div>
                  {dia.probabilidadLluvia > 30 && (
                    <div className="flex items-center gap-1">
                      <CloudRain className="w-3 h-3 text-blue-400" />
                      <span className="text-[10px] font-black text-blue-400">
                        {Math.round(dia.probabilidadLluvia)}%
                      </span>
                    </div>
                  )}
                </div>
              ))}
            </div>
          </div>
        )}
      </div>
    </motion.div>
  );
}
