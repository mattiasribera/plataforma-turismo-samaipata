'use client';

import { createContext, useContext, useState, useCallback } from 'react';
import { useNetworkStatus } from '@/hooks/useNetworkStatus';
import { GlobalOfflineBanner } from '@/components/shared/GlobalOfflineBanner';

// ── Contexto ─────────────────────────────────────────────

interface OfflineContextValue {
  /** true si hay conexión a internet */
  isOnline: boolean;
  /** Zona seleccionada manualmente por el turista (null = no seleccionada) */
  zonaActiva: string | null;
  /** Cambiar la zona activa */
  setZonaActiva: (zona: string | null) => void;
  /** Veces que la conexión cambió desde el mount */
  connectionToggles: number;
}

const OfflineContext = createContext<OfflineContextValue>({
  isOnline: true,
  zonaActiva: null,
  setZonaActiva: () => {},
  connectionToggles: 0,
});

export function useOfflineContext() {
  return useContext(OfflineContext);
}

// ── Provider ─────────────────────────────────────────────

export function OfflineProvider({ children }: { children: React.ReactNode }) {
  const { isOnline, toggleCount } = useNetworkStatus();
  const [zonaActiva, setZonaActiva] = useState<string | null>(null);

  const handleSetZona = useCallback((zona: string | null) => {
    setZonaActiva(zona);
  }, []);

  return (
    <OfflineContext.Provider
      value={{
        isOnline,
        zonaActiva,
        setZonaActiva: handleSetZona,
        connectionToggles: toggleCount,
      }}
    >
      {children}
      {!isOnline && <GlobalOfflineBanner />}
    </OfflineContext.Provider>
  );
}
