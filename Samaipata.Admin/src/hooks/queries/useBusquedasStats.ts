import { useQuery } from '@tanstack/react-query';
import type { BusquedasStats } from '../../types';
import { statsService } from '../../services/statsService';

export function useBusquedasStats() {
  return useQuery<BusquedasStats>({
    queryKey: ['busquedasStats'],
    queryFn: () => statsService.getBusquedasStats(),
    staleTime: 60_000,
  });
}
