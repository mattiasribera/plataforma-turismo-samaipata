import type { Categoria, Ubicacion, NivelPilar } from './shared';
import type { ImagenDto, UbicacionSlimDto, CategoriaSlimDto } from './shared';
import type { QueryParameters } from './shared';

export interface AtractivoTuristico {
  // Identificadores
  id: string;
  ubicacionId: string;
  categoriaId: string;

  // Objetos relacionados (Relaciones EF Core)
  ubicacion: Ubicacion;
  categoria: Categoria;

  // Información principal
  nombre: string;
  slug: string;
  descripcion: string;
  descripcionLarga?: string | null;
  imagenUrl: string;
  galeria: string[];
  galeriaImagenesJson?: string | null;

  // Datos técnicos
  altitudMetros?: number | null;
  tiempoVisitaMinutos?: number | null;
  dificultad?: string | null;
  mejorEpoca?: string | null;

  // Precios y horarios
  precioAproximado?: number | null;
  rangoPrecio?: string | null;
  moneda: string;
  horarioApertura?: string | null;
  horarioCierre?: string | null;
  diasAbiertoJson?: string | null;

  // Estados y SEO
  requiereGuia: boolean;
  esPatrimonio: boolean;
  visitasCount: number;
  likesCount?: number;
  esDestacado: boolean;
  esActivo: boolean;
  ubicacionUrl?: string | null;
  whatsApp?: string | null;
  puntuacion?: number | null;
  latitud?: number | null;
  longitud?: number | null;

  // Auditoría
  createdAt: string;
  updatedAt: string;
  deletedAt?: string | null;

  // Otros
  atractivoEtiquetas: any[];
  ordenDisplay?: number | null;
  pilarSostenibilidad: NivelPilar;
}

export interface AtractivoQueryParameters extends QueryParameters {
  destacados?: boolean;
  categoria?: string;
}
export interface AtractivoOfflineDto {
  id: string;
  nombre: string;
  slug: string;
  descripcion?: string | null;
  descripcionLarga?: string | null;
  imagenes: ImagenDto[];
  ubicacion?: UbicacionSlimDto | null;
  categoria?: CategoriaSlimDto | null;
  categoriaId?: string | null;
  ubicacionId?: string | null;
  direccion?: string | null;
  whatsApp?: string | null;
  atractivoEtiquetas?: string[] | null;
  requiereGuia: boolean;
  altitudMetros?: number | null;
  tiempoVisitaMinutos?: number | null;
  precioAproximado?: number | null;
  dificultad?: string | null;
  esPatrimonio: boolean;
  esDestacado: boolean;
  esActivo: boolean;
  visitasCount: number;
  puntuacion?: number | null;
  latitud?: number | null;
  longitud?: number | null;
  moneda: string;
  mejorEpoca?: string | null;
  pilarSostenibilidad: NivelPilar;
  diasAbiertoJsonRaw?: string | null;
  estado: string;
  motivoCierre?: string | null;
  ultimaActualizacionEstado?: string | null;
  actualizadoPorEstado?: string | null;
}
