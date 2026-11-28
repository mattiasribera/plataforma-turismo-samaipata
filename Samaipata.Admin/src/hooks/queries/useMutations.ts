import { useMutation, useQueryClient } from '@tanstack/react-query';
import type { Atractivo, Servicio, Ubicacion, DatoUtil } from '../../types';
import { api } from '../../services/api-client';

export function useCreateAtractivo() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<Atractivo>) => api.atractivos.create(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['atractivos'] }),
  });
}

export function useUpdateAtractivo() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<Atractivo> }) =>
      api.atractivos.update(id, data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['atractivos'] }),
  });
}

export function useCreateServicio() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<Servicio>) => api.servicios.create(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['servicios'] }),
  });
}

export function useUpdateServicio() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<Servicio> }) =>
      api.servicios.update(id, data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['servicios'] }),
  });
}

export function useCreateUbicacion() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<Ubicacion>) => api.ubicaciones.create(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['ubicaciones'] }),
  });
}

export function useUpdateUbicacion() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<Ubicacion> }) =>
      api.ubicaciones.update(id, data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['ubicaciones'] }),
  });
}

export function useCreateDatoUtil() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<DatoUtil>) => api.datosUtiles.create(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['datosUtiles'] }),
  });
}

export function useUpdateDatoUtil() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<DatoUtil> }) =>
      api.datosUtiles.update(id, data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['datosUtiles'] }),
  });
}
