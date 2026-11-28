// Tipos compartidos para el Wizard de creación

export interface PlantillaCampo {
  placeholder?: string;
  requerido?: boolean;
  maxLength?: number;
  ayuda?: string;
  tipo?: 'select' | 'boolean' | 'imagenes' | 'text';
  opciones?: string[];
  default?: string | boolean | number;
  min?: number;
  max?: number;
}

export interface PlantillaConfig {
  id: string;
  tipo: 'Atractivo' | 'Servicio';
  nombre: string;
  icono: string;
  descripcion: string;
  color: string;
  defaults: Record<string, string | boolean | number>;
  campos: Record<string, PlantillaCampo>;
}

export interface WizardFormData {
  // Básico
  plantillaId: string | null;
  nombre: string;
  slug: string;
  descripcion: string;
  descripcionLarga: string;
  dificultad: string;
  categoriaId: string | undefined;

  // Ubicación
  latitud: number | undefined;
  longitud: number | undefined;
  direccion: string;

  // Contacto
  whatsApp: string;
  precioAproximado: number | undefined;
  precioHasta: number | undefined;
  esGratis: boolean;
  mejorEpoca: string;

  // Extras (solo avanzado)
  esPatrimonio: boolean;
  esDestacado: boolean;
  esActivo: boolean;
}

export function crearFormDataVacio(): WizardFormData {
  return {
    plantillaId: null,
    nombre: '',
    slug: '',
    descripcion: '',
    descripcionLarga: '',
    dificultad: 'Media',
    categoriaId: undefined,
    latitud: undefined,
    longitud: undefined,
    direccion: '',
    whatsApp: '',
    precioAproximado: undefined,
    precioHasta: undefined,
    esGratis: false,
    mejorEpoca: '',
    esPatrimonio: false,
    esDestacado: false,
    esActivo: true,
  };
}

export interface FieldErrors {
  getFieldError(field: string): string | undefined;
  hasError(field: string): boolean;
  globalError: string | undefined;
  any: boolean;
}

export function generarSlug(texto: string): string {
  return texto
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '') // Eliminar acentos
    .replace(/\s+/g, '-')
    .replace(/[^\w-]+/g, '')
    .replace(/--+/g, '-')
    .replace(/^-|-$/g, '');
}
