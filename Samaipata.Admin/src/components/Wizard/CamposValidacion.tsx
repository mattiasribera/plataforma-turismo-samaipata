import { AlertCircle } from 'lucide-react';
import type { CampoWizard } from './validacion';
import { errorId } from './validacion';

/** Visual "*" next to a required label; the input itself carries aria-required. */
export function MarcaRequerido({ visible = true }: { visible?: boolean }) {
  if (!visible) return null;
  return <span aria-hidden="true" className="text-red-400 ml-0.5">*</span>;
}

export function LeyendaRequeridos() {
  return (
    <p className="text-xs text-slate-400 -mt-3 mb-6">
      <span aria-hidden="true" className="text-red-400">*</span> Campos obligatorios
    </p>
  );
}

export function ErrorCampo({ campo, mensaje }: { campo: CampoWizard; mensaje?: string }) {
  if (!mensaje) return null;
  return (
    <p id={errorId(campo)} className="flex items-start gap-1.5 text-xs text-red-400 mt-1.5">
      <AlertCircle size={14} className="flex-shrink-0 mt-px" aria-hidden="true" />
      <span>{mensaje}</span>
    </p>
  );
}

/** Notice shown under the step after a failed "Siguiente"/"Publicar". */
export function AvisoErrores({ visible }: { visible: boolean }) {
  return (
    <p role="alert" className={visible ? 'mt-6 text-sm text-red-300' : 'sr-only'}>
      {visible ? 'Revise los campos marcados en rojo para continuar.' : ''}
    </p>
  );
}
