'use client';

import { useQuery } from '@tanstack/react-query';
import api from '@/lib/api-client';

export interface ClimaData {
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

const CONDICION_EMOJI: Record<string, string> = {
  'Despejado': '☀️',
  'Soleado': '☀️',
  'Nublado': '☁️',
  'Parcialmente nublado': '⛅',
  'Lluvia': '🌧️',
  'Llovizna': '🌦️',
  'Tormenta': '⛈️',
  'Nieve': '❄️',
  'Niebla': '🌫️',
  'Neblina': '🌁',
};

export function getEmojiForCondicion(condicion: string): string {
  return CONDICION_EMOJI[condicion] ?? '🌤️';
}

export function useClima() {
  const { data: clima, isLoading: loading, error, refetch } = useQuery<ClimaData>({
    queryKey: ['clima'],
    queryFn: () => api.get<ClimaData>('/clima/samaipata').then(r => r.data),
    refetchInterval: 30 * 60 * 1000,
    staleTime: 5 * 60 * 1000,
    retry: 2,
  });

  return {
    clima: clima ?? null,
    loading,
    error: error ? 'No se pudo obtener el clima' : null,
    refrescar: refetch,
  };
}
