import { useQuery } from '@tanstack/react-query';
import { api } from '../../services/api-client';

export function useAuditoria(tab: string, page: number, filters: { email?: string; accion?: string; entidad?: string }) {
  return useQuery({
    queryKey: ['auditoria', tab, page, filters],
    queryFn: () => {
      if (tab === 'accesos') {
        return api.auditoria.getAccesos({ Page: page, ...filters });
      }
      return api.auditoria.getActividad({ Page: page, ...filters });
    },
  });
}
