'use client';

import { useState, useEffect, useCallback } from 'react';

export interface NetworkStatus {
  isOnline: boolean;
  /** Number of times the connection flipped since mount */
  toggleCount: number;
  /** Timestamp of the last status change */
  lastChanged: Date | null;
}

export function useNetworkStatus(): NetworkStatus {
  const [isOnline, setIsOnline] = useState(true);
  const [toggleCount, setToggleCount] = useState(0);
  const [lastChanged, setLastChanged] = useState<Date | null>(null);

  const goOnline = useCallback(() => {
    setIsOnline(true);
    setToggleCount((c) => c + 1);
    setLastChanged(new Date());
  }, []);

  const goOffline = useCallback(() => {
    setIsOnline(false);
    setToggleCount((c) => c + 1);
    setLastChanged(new Date());
  }, []);

  useEffect(() => {
    setIsOnline(navigator.onLine);

    window.addEventListener('online', goOnline);
    window.addEventListener('offline', goOffline);

    return () => {
      window.removeEventListener('online', goOnline);
      window.removeEventListener('offline', goOffline);
    };
  }, [goOnline, goOffline]);

  return { isOnline, toggleCount, lastChanged };
}
