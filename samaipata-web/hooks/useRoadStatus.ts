import { useQuery } from '@tanstack/react-query';
import { API_BASE_URL, API_INTERNAL_URL } from '@/config/api';
import { ROAD_STATUS } from '@/lib/theme';
import { db } from '@/lib/indexeddb';

export interface RoadStatus {
  nivelAlerta: number;
  mensajeDetalle: string | null;
  tramos: Record<string, number> | null;
  fromCache?: boolean;
}

export type RoadStatusConfig = {
  label: string;
  color: string;
  bgClass: string;
  textClass: string;
  iconName: 'check' | 'alert' | 'x';
};

export const ROAD_STATUS_CONFIG: Record<number, RoadStatusConfig> = {
  1: ROAD_STATUS[1] as RoadStatusConfig,
  2: ROAD_STATUS[2] as RoadStatusConfig,
  3: ROAD_STATUS[3] as RoadStatusConfig,
};

export const TRAMO_IDS = ['sc-la-guardia', 'la-guardia-el-torno', 'el-torno-angostura', 'angostura-bermejo', 'bermejo-cuevas', 'cuevas-samaipata'];

export function useRoadStatus() {
  const { data: roadStatus, isLoading, error, refetch } = useQuery({
    queryKey: ['roadStatus'],
    queryFn: async () => {
      const baseUrl = typeof window === 'undefined' ? API_INTERNAL_URL : API_BASE_URL;
      try {
        const response = await fetch(`${baseUrl}/v1/carretera/estado`);
        if (!response.ok) throw new Error('Failed to fetch road status');
        const data = await response.json();

        const tramosMap: Record<string, number> = {};
        if (Array.isArray(data.tramos)) {
          for (const t of data.tramos as { zona?: string; nivelAlerta?: number }[]) {
            if (t?.zona) tramosMap[t.zona] = t.nivelAlerta ?? 1;
          }
        }

        const status: RoadStatus = {
          nivelAlerta: data.nivelAlertaGeneral ?? 1,
          mensajeDetalle: data.mensajeGeneral ?? null,
          tramos: tramosMap,
          fromCache: false,
        };

        // Cache in IndexedDB for offline use
        db.saveRoadStatus({
          nivelAlertaGeneral: data.nivelAlertaGeneral ?? 1,
          mensajeGeneral: data.mensajeGeneral ?? null,
          tramos: Array.isArray(data.tramos) ? data.tramos : [],
          fechaActualizacion: data.fechaActualizacion ?? new Date().toISOString(),
          cachedAt: new Date().toISOString(),
        }).catch(() => {});

        // Also notify SW to cache in runtime cache
        if ('serviceWorker' in navigator && navigator.serviceWorker.controller) {
          navigator.serviceWorker.controller.postMessage({
            type: 'CACHE_ROAD_STATUS',
            roadStatus: status,
          });
        }

        return status;
      } catch (err) {
        // Try IndexedDB fallback
        const cached = await db.getRoadStatus().catch(() => null);
        if (cached) {
          const tramosMap: Record<string, number> = {};
          for (const t of cached.tramos) {
            tramosMap[t.zona] = t.nivelAlerta;
          }
          return {
            nivelAlerta: cached.nivelAlertaGeneral,
            mensajeDetalle: cached.mensajeGeneral,
            tramos: tramosMap,
            fromCache: true,
          };
        }
        throw err;
      }
    },
    refetchInterval: 30000,
    staleTime: 30000,
    retry: false,
  });

  const nivelAlerta = roadStatus?.nivelAlerta ?? 1;
  return {
    roadStatus,
    loading: isLoading,
    error: error instanceof Error ? error.message : null,
    refetch,
    statusConfig: ROAD_STATUS_CONFIG[nivelAlerta] || ROAD_STATUS_CONFIG[1],
    isOpen: nivelAlerta === 1,
    isCaution: nivelAlerta === 2,
    isClosed: nivelAlerta === 3,
  };
}
