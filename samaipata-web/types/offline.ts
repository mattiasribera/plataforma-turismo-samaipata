import type { AtractivoOfflineDto } from './atractivos';
import type { ServicioOfflineDto } from './servicios';
import type { AlertaOfflineDto } from './carretera';

export interface OfflineBundle {
  zona: string;
  generadoEn: string;
  version: number;
  atractivos: AtractivoOfflineDto[];
  servicios: ServicioOfflineDto[];
  alertas: AlertaOfflineDto[];
  imagenesPrecache: string[];
}
