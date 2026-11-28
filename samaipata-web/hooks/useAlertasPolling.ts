'use client';

import { useState, useEffect, useRef } from 'react';

export interface AlertaLocal {
  id: string;
  titulo: string;
  descripcion: string;
  tipo: string;
  tipoValor: number;
  severidad: string;
  severidadValor: number;
  zonaAfectada: string | null;
  fechaInicio: string;
  fechaFin: string | null;
  activa: boolean;
  creadaPor: string;
  createdAt: string;
}

export function useAlertasPolling(intervalMs = 30_000) {
  const [alertas, setAlertas] = useState<AlertaLocal[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const intervalRef = useRef<NodeJS.Timeout | null>(null);

  const fetchAlertas = async () => {
    try {
      const res = await fetch('/api/alertas');
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const json = await res.json();
      setAlertas(Array.isArray(json) ? json : json.data ?? []);
      setError(null);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchAlertas();
    intervalRef.current = setInterval(fetchAlertas, intervalMs);
    return () => { if (intervalRef.current) clearInterval(intervalRef.current); };
  }, [intervalMs]);

  return { alertas, isLoading, error };
}
