import apiClient from '../lib/api/axios-client';
import type { BusquedasStats, DashboardStats } from '../types';

// The axios response interceptor already unwraps `response.data`,
// so the second generic types the resolved value as the payload itself.
export const statsService = {
  getDashboardStats: (): Promise<DashboardStats> =>
    apiClient.get<DashboardStats, DashboardStats>('/admin/stats'),

  getBusquedasStats: (): Promise<BusquedasStats> =>
    apiClient.get<BusquedasStats, BusquedasStats>('/buscar/stats'),
};
