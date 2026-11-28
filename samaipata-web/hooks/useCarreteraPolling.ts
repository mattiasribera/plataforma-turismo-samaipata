'use client';

import { useState, useEffect, useRef } from 'react';

interface CarreteraStatus {
  nivelAlerta: number;
  mensajeDetalle: string | null;
  fechaActualizacion: string;
}

export function useCarreteraPolling(intervalMs = 30_000) {
  const [data, setData] = useState<CarreteraStatus | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const intervalRef = useRef<NodeJS.Timeout | null>(null);

  const fetchStatus = async () => {
    try {
      const res = await fetch('/api/v1/carretera/summary');
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const json = await res.json();
      setData({
        nivelAlerta: json.nivelAlerta,
        mensajeDetalle: json.reason ?? json.mensajeDetalle ?? null,
        fechaActualizacion: json.lastUpdate ?? json.fechaActualizacion ?? new Date().toISOString(),
      });
      setError(null);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchStatus();
    intervalRef.current = setInterval(fetchStatus, intervalMs);
    return () => { if (intervalRef.current) clearInterval(intervalRef.current); };
  }, [intervalMs]);

  return { data, isLoading, error };
}
