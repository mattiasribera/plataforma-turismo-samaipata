export interface AlertaOfflineDto {
  id: string;
  titulo: string;
  descripcion: string;
  tipo: string;
  tipoValor: number;
  severidad: string;
  severidadValor: number;
  zonaAfectada?: string | null;
  fechaInicio: string;
  fechaFin?: string | null;
  activa: boolean;
  creadaPor?: string | null;
  createdAt: string;
}
