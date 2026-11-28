'use client';

import { useEffect, useCallback, useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { fetchAndStoreBundle, getCachedBundle, deleteCachedBundle } from '@/lib/offline-bundles';
import { OfflineBundle } from '@/types';

export type OfflineStatus = 'idle' | 'downloading' | 'ready' | 'error';

interface UseOfflineBundleReturn {
  bundle: OfflineBundle | null;
  status: OfflineStatus;
  progress: { fetched: number; total: number } | null;
  error: string | null;
  download: () => Promise<void>;
  clearCache: () => Promise<void>;
}

export function useOfflineBundle(zona: string): UseOfflineBundleReturn {
  const queryClient = useQueryClient();

  const bundleQuery = useQuery({
    queryKey: ['offlineBundle', zona],
    queryFn: () => getCachedBundle(zona),
  });

  const downloadMutation = useMutation({
    mutationFn: () => fetchAndStoreBundle(zona),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['offlineBundle', zona] });
    },
  });

  // Listen for SW precache progress messages
  const [progress, setProgress] = useState<{ fetched: number; total: number } | null>(null);

  useEffect(() => {
    if (!('serviceWorker' in navigator)) return;

    const handleMessage = (event: MessageEvent) => {
      if (event.data?.type === 'PRECACHE_IMAGES_PROGRESS') {
        setProgress({ fetched: event.data.fetched, total: event.data.total });
      }
    };

    navigator.serviceWorker.addEventListener('message', handleMessage);
    return () => navigator.serviceWorker.removeEventListener('message', handleMessage);
  }, []);

  // Reset progress when download starts
  useEffect(() => {
    if (downloadMutation.isPending) {
      setProgress(null);
    }
  }, [downloadMutation.isPending]);

  const status: OfflineStatus = downloadMutation.isPending
    ? 'downloading'
    : downloadMutation.isError
      ? 'error'
      : bundleQuery.data
        ? 'ready'
        : 'idle';

  const download = useCallback(async () => {
    await downloadMutation.mutateAsync();
  }, [downloadMutation]);

  const clearCache = useCallback(async () => {
    await deleteCachedBundle(zona);
    queryClient.setQueryData(['offlineBundle', zona], undefined);
    setProgress(null);
  }, [zona, queryClient]);

  const errorMsg = downloadMutation.error instanceof Error
    ? downloadMutation.error.message
    : downloadMutation.error
      ? 'Error descargando bundle offline'
      : null;

  return {
    bundle: bundleQuery.data ?? null,
    status,
    progress,
    error: errorMsg,
    download,
    clearCache,
  };
}
