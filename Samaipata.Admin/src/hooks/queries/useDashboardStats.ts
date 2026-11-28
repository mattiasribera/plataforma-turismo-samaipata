import { useQuery } from '@tanstack/react-query';
import type { DashboardStats } from '../../types';
import { statsService } from '../../services/statsService';

export function useDashboardStats() {
  return useQuery<DashboardStats>({
    queryKey: ['dashboardStats'],
    queryFn: () => statsService.getDashboardStats(),
    staleTime: 30_000,
    retry: 2,
  });
}
