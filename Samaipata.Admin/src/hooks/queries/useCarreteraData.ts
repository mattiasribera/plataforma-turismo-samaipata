import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getBaseUrl } from '../../lib/api/config';

const API_URL = getBaseUrl();

interface TramoEstado {
  zona: string;
  nivelAlerta: number;
  mensaje: string | null;
  fuente?: 'abc' | 'manual';
}

interface CarreteraData {
  nivelAlertaGeneral: number;
  mensajeGeneral: string | null;
  fechaActualizacion: string;
  actualizadoPor: string | null;
  manualOverrideEnabled: boolean;
  overrideExpiresAt: string | null;
  overrideReason: string | null;
  tramos: TramoEstado[];
}

async function fetchTramos(): Promise<CarreteraData> {
  const response = await fetch(`${API_URL}/v1/carretera/tramos`, {
    credentials: 'include',
  });
  if (!response.ok) throw new Error('Error al cargar estado de carretera');
  return response.json();
}

async function updateTramos(data: { nivelAlerta: number; mensajeGeneral: string | null; tramos: { zona: string; nivelAlerta: number; mensaje: string | null; fuente: string }[] }): Promise<CarreteraData> {
  const response = await fetch(`${API_URL}/v1/carretera/tramos`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(data),
  });
  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(errorText || `HTTP ${response.status}`);
  }
  return response.json();
}

export function useCarreteraData() {
  return useQuery<CarreteraData>({
    queryKey: ['carreteraEstado'],
    queryFn: fetchTramos,
    staleTime: 30_000,
    refetchInterval: 30_000,
    retry: 2,
  });
}

export function useUpdateTramos() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: { nivelAlerta: number; mensajeGeneral: string | null; tramos: { zona: string; nivelAlerta: number; mensaje: string | null; fuente: string }[] }) => updateTramos(data),
    onSuccess: (result) => {
      queryClient.setQueryData(['carreteraEstado'], result);
    },
  });
}
