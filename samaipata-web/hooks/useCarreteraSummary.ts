'use client';

import { useQuery } from '@tanstack/react-query';
import { API_BASE_URL } from '@/src/config/api';

export interface CarreteraSummaryApi {
  status: string;
  reason: string | null;
  isManual: boolean;
  nivelAlerta: number;
  lastUpdate: string | null;
  actualizadoPor: string | null;
}

export function useCarreteraSummary() {
  const query = useQuery({
    queryKey: ['carreteraSummary'],
    queryFn: async () => {
      const res = await fetch(`${API_BASE_URL}/v1/carretera/summary`);
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const data: CarreteraSummaryApi = await res.json();
      return data;
    },
    staleTime: 25_000,
    refetchInterval: 30_000,
    retry: 1,
  });

  return {
    summary: query.data ?? null,
    loading: query.isLoading,
    error: query.error instanceof Error ? query.error.message : null,
  };
}
