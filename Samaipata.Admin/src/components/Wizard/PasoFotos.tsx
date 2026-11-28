import { ImageUploader } from '../ImageUploader';
import type { GaleriaImagen } from '../../types';
import type { PlantillaConfig } from './types';
import type { ValidacionCampos } from './validacion';
import { campoId, errorId } from './validacion';
import { ErrorCampo, MarcaRequerido } from './CamposValidacion';

interface PasoFotosProps {
  plantilla: PlantillaConfig | null;
  imagenes: GaleriaImagen[];
  onImagenesChange: (imgs: GaleriaImagen[]) => void;
  onImageError: (msg: string) => void;
  imageFolder: string;
  validacion: ValidacionCampos;
}

// ════════════════════════════════════════════════════════════════
// PASO 3: FOTOS
// ════════════════════════════════════════════════════════════════
export function PasoFotos({
  plantilla,
  imagenes,
  onImagenesChange,
  onImageError,
  imageFolder,
  validacion,
}: PasoFotosProps) {
  const fotos = plantilla?.campos?.fotos;
  const error = validacion.errores.fotos;

  return (
    <div
      id={campoId('fotos')}
      tabIndex={-1}
      role="group"
      aria-labelledby="wizard-fotos-label"
      aria-describedby={[error ? errorId('fotos') : null, 'wizard-fotos-ayuda'].filter(Boolean).join(' ')}
      className="space-y-3 rounded-xl focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-500"
    >
      <p id="wizard-fotos-label" className="block text-sm font-medium text-slate-300">
        Fotos <MarcaRequerido visible={validacion.requeridos.has('fotos')} />
        <span className="text-slate-500 font-normal ml-2">
          (mín. {fotos?.min || 1}, máx. {fotos?.max || 10})
        </span>
      </p>
      <p id="wizard-fotos-ayuda" className="text-xs text-slate-500">
        <span className="block">{fotos?.ayuda || 'La primera foto será la imagen principal.'}</span>
        <span className="block">Puede subirlas desde su computadora o elegirlas de la biblioteca.</span>
      </p>
      <ErrorCampo campo="fotos" mensaje={error} />
      <ImageUploader
        images={imagenes}
        onImagesChange={onImagenesChange}
        folder={imageFolder}
        maxFiles={fotos?.max || 10}
        onError={onImageError}
      />
    </div>
  );
}
