import type { Categoria, Ubicacion, NivelPilar } from './shared';
import type { ImagenDto, UbicacionSlimDto, CategoriaSlimDto } from './shared';
import type { QueryParameters } from './shared';

export interface ServicioTuristico {
  id: string;
  ubicacionId?: string | null;
  ubicacion?: Ubicacion | null;
  categoriaId?: string | null;
  categoria?: Categoria | null;
  subcategoria?: string | null;
  nombre: string;
  slug: string;
  descripcion?: string | null;
  imagenPrincipal?: string | null;
  galeria: string[];
  galeriaImagenesJson?: string | null;
  precioDesde?: number | null;
  precioHasta?: number | null;
  moneda: string;
  capacidad?: number | null;
  serviciosIncluidosJson?: string | null;
  aceptaMascotas: boolean;
  opcionesVeganas: boolean;
  idiomas?: string | null;
  horarioAtencion?: string | null;
  direccion?: string | null;
  telefono?: string | null;
  latitud?: number | null;
  longitud?: number | null;
  categoriaNombre?: string | null;
  ubicacionUrl?: string | null;
  whatsApp?: string | null;
  puntuacion?: number | null;
  esDestacado?: boolean;
  esActivo: boolean;
  pilarSostenibilidad: NivelPilar;
  createdAt: string;
  updatedAt: string;
  deletedAt?: string | null;
}

export interface ServicioQueryParameters extends QueryParameters {
  destacados?: boolean;
  categoria?: string;
  subcategoria?: string;
}
export interface ServicioOfflineDto {
  id: string;
  nombre: string;
  slug: string;
  descripcion?: string | null;
  subcategoria?: string | null;
  ubicacionId?: string | null;
  categoriaId?: string | null;
  imagenes: ImagenDto[];
  ubicacion?: UbicacionSlimDto | null;
  categoria?: CategoriaSlimDto | null;
  categoriaNombre?: string | null;
  precioDesde?: number | null;
  precioHasta?: number | null;
  moneda: string;
  capacidad?: number | null;
  aceptaMascotas: boolean;
  opcionesVeganas: boolean;
  idiomas?: string | null;
  horarioAtencion?: string | null;
  esActivo: boolean;
  direccion?: string | null;
  whatsApp?: string | null;
  telefono?: string | null;
  latitud?: number | null;
  longitud?: number | null;
  esDestacado: boolean;
  puntuacion?: number | null;
  pilarSostenibilidad: NivelPilar;
  serviciosIncluidosJsonRaw?: string | null;
}
