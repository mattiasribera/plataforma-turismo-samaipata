import type { Atractivo, AtractivoQueryParameters, PagedResult } from '../types';
import apiClient from '../lib/api/axios-client';

export const atractivosService = {
  getAll: (params: AtractivoQueryParameters = {}) =>
    apiClient.get<PagedResult<Atractivo>>('/atractivos', { params }),

  getById: (id: string) =>
    apiClient.get<Atractivo>(`/atractivos/${id}`),

  create: (data: Partial<Atractivo>) =>
    apiClient.post<Atractivo>('/atractivos', data),

  update: (id: string, data: Partial<Atractivo>) =>
    apiClient.put(`/atractivos/${id}`, data),

  delete: (id: string) =>
    apiClient.delete(`/atractivos/${id}`),
};
