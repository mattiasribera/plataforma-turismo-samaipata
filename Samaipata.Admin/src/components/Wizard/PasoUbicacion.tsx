import { MapPin, Navigation, Edit3 } from 'lucide-react';
import { MapaPicker } from './MapaPicker';
import type { PlantillaConfig, FieldErrors } from './types';
import type { ValidacionCampos } from './validacion';
import { campoId, errorId } from './validacion';
import { ErrorCampo, MarcaRequerido } from './CamposValidacion';

interface PasoUbicacionProps {
  plantilla: PlantillaConfig | null;
  latitud: number | undefined;
  longitud: number | undefined;
  direccion: string;
  onCoordenadasChange: (lat: number, lng: number) => void;
  onDireccionChange: (val: string) => void;
  fieldErrors: FieldErrors;
  validacion: ValidacionCampos;
}

// ════════════════════════════════════════════════════════════════
// PASO 2: UBICACIÓN
// ════════════════════════════════════════════════════════════════
export function PasoUbicacion({
  plantilla,
  latitud,
  longitud,
  direccion,
  onCoordenadasChange,
  onDireccionChange,
  fieldErrors,
  validacion,
}: PasoUbicacionProps) {
  const coordsRequeridas = validacion.requeridos.has('ubicacion');
  const errorUbicacion = validacion.errores.ubicacion
    ?? fieldErrors.getFieldError('Latitud')
    ?? fieldErrors.getFieldError('Longitud');

  return (
    <div className="space-y-6">
      {/* Instrucción */}
      <div className="bg-slate-800 rounded-xl border border-slate-700 p-4">
        <div className="flex items-center gap-2 mb-2">
          <MapPin className="h-5 w-5 text-emerald-400" />
          <h3 id="wizard-ubicacion-label" className="text-sm font-semibold text-slate-200">
            Ubicación en el mapa <MarcaRequerido visible={coordsRequeridas} />
          </h3>
        </div>
        <p className="text-xs text-slate-400 leading-relaxed">
          Haga <strong className="text-slate-300">clic en el mapa</strong> donde se encuentra este lugar.
          No necesita coordenadas exactas; el pin se puede ajustar después.
        </p>
      </div>

      {/* Mapa interactivo (focus target when the location is missing) */}
      <div
        id={campoId('ubicacion')}
        tabIndex={-1}
        role="group"
        aria-labelledby="wizard-ubicacion-label"
        aria-describedby={errorUbicacion ? errorId('ubicacion') : undefined}
        className={`rounded-xl focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-500 ${errorUbicacion ? 'ring-1 ring-red-500 ring-offset-4 ring-offset-slate-800' : ''}`}
      >
        <MapaPicker
          latitud={latitud}
          longitud={longitud}
          onCoordenadasChange={onCoordenadasChange}
          height="400px"
        />
      </div>
      <ErrorCampo campo="ubicacion" mensaje={errorUbicacion} />

      {/* Estado de la ubicación */}
      {latitud !== undefined && longitud !== undefined ? (
        <div className="flex items-center gap-2 px-4 py-3 bg-emerald-500/10 rounded-xl border border-emerald-500/20">
          <MapPin className="h-4 w-4 text-emerald-400 flex-shrink-0" />
          <span className="text-sm text-emerald-300">
            Ubicación marcada correctamente
          </span>
          <span className="text-xs text-emerald-500 ml-auto font-mono">
            {latitud.toFixed(4)}, {longitud.toFixed(4)}
          </span>
        </div>
      ) : coordsRequeridas && !errorUbicacion ? (
        <div className="flex items-center gap-2 px-4 py-3 bg-amber-500/10 rounded-xl border border-amber-500/20">
          <Navigation className="h-4 w-4 text-amber-400 flex-shrink-0" />
          <span className="text-sm text-amber-300">
            Haga clic en el mapa para marcar la ubicación
          </span>
        </div>
      ) : null}

      {/* Dirección / Referencia */}
      <div>
        <label htmlFor="wizard-direccion" className="block text-sm font-medium text-slate-300 mb-1.5">
          Dirección o referencia
          {plantilla?.campos?.direccion?.requerido && <span className="text-red-400 ml-1">*</span>}
        </label>
        <div className="relative">
          <Edit3 className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-slate-500" />
          <input
            id="wizard-direccion"
            type="text"
            value={direccion}
            onChange={e => onDireccionChange(e.target.value)}
            placeholder={plantilla?.campos?.direccion?.placeholder || 'Ej: A 3km del centro, sobre la carretera principal'}
            className="w-full pl-10 pr-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
          />
        </div>
        <p className="text-xs text-slate-500 mt-1">
          {plantilla?.campos?.direccion?.ayuda || 'Describe cómo llegar al lugar desde puntos conocidos.'}
        </p>
      </div>
    </div>
  );
}
