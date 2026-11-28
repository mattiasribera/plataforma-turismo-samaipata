import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { configService, type PortalConfig } from '../../services/configService';

export function useConfig() {
  return useQuery({
    queryKey: ['portalConfig'],
    queryFn: () => configService.get(),
    staleTime: 30_000,
  });
}

export function useUpdateConfig() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<PortalConfig>) => configService.save(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['portalConfig'] }),
  });
}
