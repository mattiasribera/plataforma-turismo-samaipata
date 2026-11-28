import { Mountain, Landmark, UtensilsCrossed, Bed, Compass, AlertCircle } from 'lucide-react';
import type { Categoria } from '../../types';
import type { PlantillaConfig, FieldErrors } from './types';
import type { ValidacionCampos } from './validacion';
import { bordeCampo, campoId, errorId, propsCampo } from './validacion';
import { ErrorCampo, MarcaRequerido } from './CamposValidacion';

const ICON_MAP: Record<string, React.ElementType> = {
  'Mountain': Mountain,
  'Landmark': Landmark,
  'UtensilsCrossed': UtensilsCrossed,
  'Bed': Bed,
  'Compass': Compass,
};

const COLOR_MAP: Record<string, string> = {
  emerald: 'border-emerald-500 bg-emerald-500/10 text-emerald-400',
  purple: 'border-purple-500 bg-purple-500/10 text-purple-400',
  orange: 'border-orange-500 bg-orange-500/10 text-orange-400',
  blue: 'border-blue-500 bg-blue-500/10 text-blue-400',
  teal: 'border-teal-500 bg-teal-500/10 text-teal-400',
};

const COLOR_HOVER: Record<string, string> = {
  emerald: 'hover:border-emerald-400',
  purple: 'hover:border-purple-400',
  orange: 'hover:border-orange-400',
  blue: 'hover:border-blue-400',
  teal: 'hover:border-teal-400',
};

interface PasoBasicoProps {
  plantillas: PlantillaConfig[];
  plantillaSeleccionada: string | null;
  onSelectPlantilla: (id: string) => void;
  nombre: string;
  onNombreChange: (val: string) => void;
  descripcion: string;
  onDescripcionChange: (val: string) => void;
  dificultad: string;
  onDificultadChange: (val: string) => void;
  modoEdicion: boolean;
  fieldErrors: FieldErrors;
  validacion: ValidacionCampos;
  categorias?: Categoria[];
  categoriaId?: string;
  onCategoriaChange?: (val: string) => void;
  subcategoria?: string;
  onSubcategoriaChange?: (val: string) => void;
}

// ════════════════════════════════════════════════════════════════
// PASO 1: LO BÁSICO
// ════════════════════════════════════════════════════════════════
export function PasoBasico({
  plantillas,
  plantillaSeleccionada,
  onSelectPlantilla,
  nombre,
  onNombreChange,
  descripcion,
  onDescripcionChange,
  dificultad,
  onDificultadChange,
  modoEdicion,
  fieldErrors,
  validacion,
  categorias,
  categoriaId,
  onCategoriaChange,
  subcategoria,
  onSubcategoriaChange,
}: PasoBasicoProps) {
  const plantillaActiva = plantillas.find(p => p.id === plantillaSeleccionada);
  const descMaxLength = plantillaActiva?.campos?.descripcion?.maxLength || 300;
  const { errores, requeridos } = validacion;
  // Client errors first; fall back to errors returned by the API (400).
  const errorNombre = errores.nombre ?? fieldErrors.getFieldError('Nombre');
  const errorDescripcion = errores.descripcion ?? fieldErrors.getFieldError('Descripcion');
  const errorCategoria = errores.categoria ?? fieldErrors.getFieldError('CategoriaId');

  return (
    <div className="space-y-6">
      {/* ── Selector de Plantilla ──────────────────────────── */}
      {!modoEdicion && (
        <div
          role="group"
          aria-labelledby="wizard-plantilla-label"
          aria-describedby={errores.plantilla ? errorId('plantilla') : undefined}
        >
          <p id="wizard-plantilla-label" className="block text-sm font-semibold text-slate-200 mb-3">
            ¿Qué tipo de lugar está agregando? <MarcaRequerido visible={requeridos.has('plantilla')} />
          </p>
          <div className={`grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3 rounded-xl ${errores.plantilla ? 'ring-1 ring-red-500 ring-offset-4 ring-offset-slate-800' : ''}`}>
            {plantillas.map((p, idx) => {
              const Icono = ICON_MAP[p.icono] || Mountain;
              const isSelected = plantillaSeleccionada === p.id;
              const colorClass = isSelected 
                ? COLOR_MAP[p.color] || COLOR_MAP.emerald
                : `bg-slate-800 border-slate-600 text-slate-400 ${COLOR_HOVER[p.color] || ''}`;

              return (
                <button
                  key={p.id}
                  id={idx === 0 ? campoId('plantilla') : undefined}
                  type="button"
                  aria-pressed={isSelected}
                  onClick={() => onSelectPlantilla(p.id)}
                  className={`flex flex-col items-center gap-2 p-4 rounded-xl border-2 transition-all duration-200 ${colorClass} ${
                    isSelected ? 'shadow-lg scale-[1.02]' : 'hover:bg-slate-750'
                  }`}
                >
                  <Icono size={24} />
                  <span className="text-xs font-semibold text-center leading-tight">{p.nombre}</span>
                </button>
              );
            })}
          </div>
          {errores.plantilla ? (
            <ErrorCampo campo="plantilla" mensaje={errores.plantilla} />
          ) : !plantillaSeleccionada && (
            <p className="flex items-center gap-1.5 text-xs text-amber-400 mt-2">
              <AlertCircle size={14} aria-hidden="true" /> Seleccione un tipo para continuar
            </p>
          )}
        </div>
      )}

      {/* ── Nombre ─────────────────────────────────────────── */}
      <div>
        <label htmlFor={campoId('nombre')} className="block text-sm font-medium text-slate-300 mb-1.5">
          Nombre <MarcaRequerido visible={requeridos.has('nombre')} />
        </label>
        <input
          {...propsCampo('nombre', validacion, {
            mensaje: errorNombre,
            ayudaId: plantillaActiva?.campos?.nombre?.ayuda ? 'wizard-nombre-ayuda' : undefined,
          })}
          type="text"
          value={nombre}
          onChange={e => onNombreChange(e.target.value)}
          placeholder={plantillaActiva?.campos?.nombre?.placeholder || 'Nombre del lugar'}
          maxLength={100}
          className={`w-full px-4 py-2.5 bg-slate-700 border ${bordeCampo(errorNombre)} rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500`}
        />
        <ErrorCampo campo="nombre" mensaje={errorNombre} />
        {plantillaActiva?.campos?.nombre?.ayuda && (
          <p id="wizard-nombre-ayuda" className="text-xs text-slate-500 mt-1">{plantillaActiva.campos.nombre.ayuda}</p>
        )}
      </div>

      {/* ── Categoría y Subcategoría (solo servicios) ──────── */}
      {categorias && onCategoriaChange && (
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label htmlFor={campoId('categoria')} className="block text-sm font-medium text-slate-300 mb-1.5">
              Categoría <MarcaRequerido visible={requeridos.has('categoria')} />
            </label>
            <select
              {...propsCampo('categoria', validacion, { mensaje: errorCategoria })}
              value={categoriaId || ''}
              onChange={e => onCategoriaChange(e.target.value)}
              className={`w-full px-4 py-2.5 bg-slate-700 border ${bordeCampo(errorCategoria)} rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500`}
            >
              <option value="">Seleccione una categoría...</option>
              {categorias.map(cat => (
                <option key={cat.id} value={cat.id}>{cat.nombre}</option>
              ))}
            </select>
            <ErrorCampo campo="categoria" mensaje={errorCategoria} />
          </div>
          {onSubcategoriaChange && (
            <div>
              <label htmlFor="wizard-subcategoria" className="block text-sm font-medium text-slate-300 mb-1.5">Subcategoría</label>
              <input
                id="wizard-subcategoria"
                type="text"
                value={subcategoria || ''}
                onChange={e => onSubcategoriaChange(e.target.value)}
                placeholder="Ej: Hotel Boutique"
                className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
              />
            </div>
          )}
        </div>
      )}

      {/* ── Descripción ────────────────────────────────────── */}
      <div>
        <label htmlFor={campoId('descripcion')} className="block text-sm font-medium text-slate-300 mb-1.5">
          Descripción <MarcaRequerido visible={requeridos.has('descripcion')} />
        </label>
        <textarea
          {...propsCampo('descripcion', validacion, { mensaje: errorDescripcion, ayudaId: 'wizard-descripcion-ayuda' })}
          value={descripcion}
          onChange={e => onDescripcionChange(e.target.value)}
          placeholder={plantillaActiva?.campos?.descripcion?.placeholder || 'Describe el lugar...'}
          maxLength={descMaxLength}
          rows={3}
          className={`w-full px-4 py-2.5 bg-slate-700 border ${bordeCampo(errorDescripcion)} rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500 resize-none`}
        />
        <ErrorCampo campo="descripcion" mensaje={errorDescripcion} />
        <div className="flex justify-between mt-1">
          <p id="wizard-descripcion-ayuda" className="text-xs text-slate-500">{plantillaActiva?.campos?.descripcion?.ayuda}</p>
          <span className={`text-xs ${descripcion.length > descMaxLength * 0.9 ? 'text-amber-400' : 'text-slate-500'}`}>
            {descripcion.length}/{descMaxLength}
          </span>
        </div>
      </div>

      {/* ── Dificultad (solo para atractivos) ───────────────── */}
      {plantillaActiva?.campos?.dificultad && (
        <div>
          <label className="block text-sm font-medium text-slate-300 mb-1.5">Dificultad</label>
          <div className="flex gap-2">
            {plantillaActiva.campos.dificultad.opciones?.map(op => (
              <button
                key={op}
                type="button"
                onClick={() => onDificultadChange(op)}
                className={`flex-1 py-2 px-3 rounded-xl border text-sm font-medium transition-all ${
                  dificultad === op
                    ? op === 'Baja' ? 'border-green-500 bg-green-500/15 text-green-400'
                      : op === 'Media' ? 'border-yellow-500 bg-yellow-500/15 text-yellow-400'
                      : 'border-red-500 bg-red-500/15 text-red-400'
                    : 'border-slate-600 text-slate-400 hover:border-slate-500'
                }`}
              >
                {op}
              </button>
            ))}
          </div>
          <p className="text-xs text-slate-500 mt-1">{plantillaActiva.campos.dificultad.ayuda}</p>
        </div>
      )}

    </div>
  );
}
