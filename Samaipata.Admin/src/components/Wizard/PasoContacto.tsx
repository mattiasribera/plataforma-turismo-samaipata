import { Phone, DollarSign, Calendar, Save, Loader2 } from 'lucide-react';
import type { PlantillaConfig, WizardFormData, FieldErrors } from './types';
import type { ValidacionCampos } from './validacion';
import { bordeCampo, campoId, propsCampo } from './validacion';
import { ErrorCampo, MarcaRequerido } from './CamposValidacion';
import type { GaleriaImagen } from '../../types';

interface PasoContactoProps {
  plantilla: PlantillaConfig | null;
  formData: WizardFormData;
  imagenes: GaleriaImagen[];
  onFieldChange: (campo: keyof WizardFormData, valor: WizardFormData[keyof WizardFormData]) => void;
  onPublicar: () => void;
  guardando: boolean;
  modoEdicion: boolean;
  validacion: ValidacionCampos;
  fieldErrors: FieldErrors;
}

// ════════════════════════════════════════════════════════════════
// PASO 3: LOGÍSTICA Y PUBLICACIÓN
// ════════════════════════════════════════════════════════════════
export function PasoContacto({
  plantilla,
  formData,
  imagenes,
  onFieldChange,
  onPublicar,
  guardando,
  modoEdicion,
  validacion,
  fieldErrors,
}: PasoContactoProps) {
  const { errores, requeridos } = validacion;
  const errorWhatsApp = errores.whatsApp ?? fieldErrors.getFieldError('WhatsApp');
  const errorPrecio = errores.precio
    ?? fieldErrors.getFieldError('PrecioAproximado')
    ?? fieldErrors.getFieldError('PrecioDesde');

  return (
    <div className="space-y-6">
      {/* ── WhatsApp ──────────────────────────────────────── */}
      <div>
        <label htmlFor={campoId('whatsApp')} className="flex items-center gap-2 text-sm font-medium text-slate-300 mb-1.5">
          <Phone className="h-4 w-4 text-green-400" aria-hidden="true" />
          <span>WhatsApp de contacto <MarcaRequerido visible={requeridos.has('whatsApp')} /></span>
        </label>
        <input
          {...propsCampo('whatsApp', validacion, { mensaje: errorWhatsApp, ayudaId: 'wizard-whatsApp-ayuda' })}
          type="tel"
          value={formData.whatsApp}
          onChange={e => onFieldChange('whatsApp', e.target.value)}
          placeholder={plantilla?.campos?.whatsApp?.placeholder || '+591 7XXXXXXX'}
          className={`w-full px-4 py-2.5 bg-slate-700 border ${bordeCampo(errorWhatsApp)} rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-green-500 focus:ring-1 focus:ring-green-500`}
        />
        <ErrorCampo campo="whatsApp" mensaje={errorWhatsApp} />
        <p id="wizard-whatsApp-ayuda" className="text-xs text-slate-500 mt-1">
          {plantilla?.campos?.whatsApp?.ayuda || 'Los turistas le contactarán por este número.'}
        </p>
      </div>

      {/* ── Precio ─────────────────────────────────────────── */}
      <div>
        <p className="flex items-center gap-2 text-sm font-medium text-slate-300 mb-1.5">
          <DollarSign className="h-4 w-4 text-amber-400" aria-hidden="true" />
          <span>Rango de Precios (Bs) <MarcaRequerido visible={requeridos.has('precio')} /></span>
        </p>
        <div className="grid grid-cols-2 gap-3">
          <div>
            <label htmlFor={campoId('precio')} className="block text-xs text-slate-500 mb-1">Mínimo</label>
            <input
              {...propsCampo('precio', validacion, { mensaje: errorPrecio })}
              type="number"
              value={formData.esGratis ? 0 : (formData.precioAproximado ?? '')}
              onChange={e => onFieldChange('precioAproximado', e.target.value ? Number(e.target.value) : undefined)}
              placeholder="Ej: 25"
              min={0}
              disabled={formData.esGratis}
              className={`w-full px-4 py-2.5 bg-slate-700 border ${bordeCampo(errorPrecio)} rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-amber-500 focus:ring-1 focus:ring-amber-500 disabled:opacity-50 disabled:cursor-not-allowed`}
            />
          </div>
          <div>
            <label htmlFor="wizard-precio-hasta" className="block text-xs text-slate-500 mb-1">Máximo</label>
            <input
              id="wizard-precio-hasta"
              type="number"
              value={formData.esGratis ? 0 : (formData.precioHasta ?? '')}
              onChange={e => onFieldChange('precioHasta', e.target.value ? Number(e.target.value) : undefined)}
              placeholder="Ej: 80"
              min={0}
              disabled={formData.esGratis}
              className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-amber-500 focus:ring-1 focus:ring-amber-500 disabled:opacity-50 disabled:cursor-not-allowed"
            />
          </div>
        </div>
        <ErrorCampo campo="precio" mensaje={errorPrecio} />
        <div className="flex items-center gap-3 mt-2">
          <label className="flex items-center gap-2 px-3 py-2 bg-slate-700 border border-slate-600 rounded-xl cursor-pointer select-none hover:bg-slate-650 transition-colors">
            <input
              type="checkbox"
              checked={formData.esGratis}
              onChange={e => {
                onFieldChange('esGratis', e.target.checked);
                if (e.target.checked) {
                  onFieldChange('precioAproximado', 0);
                  onFieldChange('precioHasta', 0);
                }
              }}
              className="w-4 h-4 rounded border-slate-500 text-emerald-500 focus:ring-emerald-500"
            />
            <span className="text-sm text-slate-300 whitespace-nowrap">Gratis</span>
          </label>
        </div>
        <p className="text-xs text-slate-500 mt-1">
          {formData.esGratis ? 'Marcado como gratuito' : 'Rango de precios aproximado del servicio'}
        </p>
      </div>

      {/* ── Mejor época ──────────────────────────────────── */}
      {plantilla?.campos?.mejorEpoca && (
        <div>
          <label htmlFor="wizard-mejor-epoca" className="flex items-center gap-2 text-sm font-medium text-slate-300 mb-1.5">
            <Calendar className="h-4 w-4 text-purple-400" />
            Mejor época para visitar
          </label>
          <input
            id="wizard-mejor-epoca"
            type="text"
            value={formData.mejorEpoca}
            onChange={e => onFieldChange('mejorEpoca', e.target.value)}
            placeholder={plantilla.campos.mejorEpoca.placeholder || 'Ej: Mayo a Octubre'}
            className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-purple-500 focus:ring-1 focus:ring-purple-500"
          />
        </div>
      )}

      {/* ── Resumen antes de publicar ─────────────────────── */}
      <div className="bg-slate-800 rounded-xl border border-slate-700 p-5">
        <h3 className="text-sm font-bold text-slate-200 mb-3">
          Resumen — Revise antes de publicar
        </h3>
        <div className="space-y-2 text-sm">
          <div className="flex justify-between">
            <span className="text-slate-400">Tipo:</span>
            <span className="text-slate-200 font-medium">{plantilla?.nombre || '—'}</span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">Nombre:</span>
            <span className="text-slate-200 font-medium">{formData.nombre || '—'}</span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">Descripción:</span>
            <span className="text-slate-200 font-medium">{formData.descripcion ? `${formData.descripcion.length} caracteres` : '—'}</span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">Fotos:</span>
            <span className={`font-medium ${imagenes.length > 0 ? 'text-emerald-400' : 'text-red-400'}`}>
              {imagenes.length > 0 ? `${imagenes.length} subida${imagenes.length > 1 ? 's' : ''}` : 'Sin fotos'}
            </span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">Ubicación:</span>
            <span className={`font-medium ${formData.latitud !== undefined ? 'text-emerald-400' : 'text-amber-400'}`}>
              {formData.latitud !== undefined ? 'Marcada en mapa' : 'Sin marcar'}
            </span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">Precio:</span>
            <span className="text-slate-200 font-medium">
              {formData.esGratis ? 'Gratis' : 
               formData.precioAproximado != null && formData.precioHasta != null ? `${formData.precioAproximado} - ${formData.precioHasta} Bs` :
               formData.precioAproximado != null ? `Desde ${formData.precioAproximado} Bs` : '—'}
            </span>
          </div>
          <div className="flex justify-between">
            <span className="text-slate-400">WhatsApp:</span>
            <span className="text-slate-200 font-medium">{formData.whatsApp || '—'}</span>
          </div>
        </div>
      </div>

      {/* ── Botón Publicar ────────────────────────────────── */}
      <button
        type="button"
        onClick={onPublicar}
        disabled={guardando}
        className="w-full py-3 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 disabled:cursor-not-allowed
          text-white font-bold text-base rounded-xl transition-colors flex items-center justify-center gap-2 shadow-lg shadow-emerald-600/20"
      >
        {guardando ? (
          <>
            <Loader2 className="animate-spin h-5 w-5" />
            {modoEdicion ? 'Guardando cambios...' : 'Publicando...'}
          </>
        ) : (
          <>
            <Save className="h-5 w-5" />
            {modoEdicion ? 'Guardar Cambios' : 'Publicar'}
          </>
        )}
      </button>
    </div>
  );
}
