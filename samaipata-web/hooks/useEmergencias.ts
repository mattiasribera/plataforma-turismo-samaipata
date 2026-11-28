'use client';

import { useQuery } from '@tanstack/react-query';
import { API_BASE_URL } from '@/src/config/api';

export interface ContactoEmergencia {
  id: string;
  categoria: string;
  nombre: string;
  descripcion?: string;
  telefono: string;
  icono?: string;
  latitud?: number;
  longitud?: number;
  direccion?: string;
  ordenDisplay: number;
}

export interface EmergenciaResponse {
  hospitales: ContactoEmergencia[];
  policia: ContactoEmergencia[];
  farmacias: ContactoEmergencia[];
  otros: ContactoEmergencia[];
  lastUpdated: string;
}

export function useEmergencias() {
  const { data: emergencias, isLoading: loading, error } = useQuery<EmergenciaResponse>({
    queryKey: ['emergencias'],
    queryFn: async () => {
      const response = await fetch(`${API_BASE_URL}/datosutiles/emergencias`);
      if (!response.ok) throw new Error('Failed to fetch');
      return response.json();
    },
    staleTime: 60 * 60 * 1000,
    gcTime: 90 * 60 * 1000,
    retry: 2,
  });

  return {
    emergencias: emergencias ?? null,
    loading,
    error: error ? (error instanceof Error ? error.message : 'Error al cargar emergencias') : null,
  };
}
