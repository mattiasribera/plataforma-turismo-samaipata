import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import type { CampoWizard, ErroresCampos } from './validacion';
import { campoId } from './validacion';

interface Opciones {
  /** All current errors (recomputed by the form on every data change). */
  erroresActuales: ErroresCampos;
  /** Fields shown in each step, in on-screen order. */
  camposPorPaso: CampoWizard[][];
  /** Current step; focus runs after the step is rendered. */
  pasoActual: number;
}

/**
 * Per-step validation state for the wizards.
 * Errors are only shown after "Siguiente"/"Publicar" for the fields that failed;
 * each message is derived from the live data, so it disappears as soon as the
 * user fixes that field.
 */
export function useValidacionWizard({ erroresActuales, camposPorPaso, pasoActual }: Opciones) {
  const [camposMarcados, setCamposMarcados] = useState<CampoWizard[]>([]);
  const focoPendiente = useRef<CampoWizard | null>(null);

  const errores = useMemo(() => {
    const visibles: ErroresCampos = {};
    for (const campo of camposMarcados) {
      const mensaje = erroresActuales[campo];
      if (mensaje) visibles[campo] = mensaje;
    }
    return visibles;
  }, [camposMarcados, erroresActuales]);

  // Move focus to the first invalid field once it is on screen.
  useEffect(() => {
    const campo = focoPendiente.current;
    if (!campo) return;
    focoPendiente.current = null;
    const el = document.getElementById(campoId(campo));
    if (el) {
      el.focus({ preventScroll: true });
      el.scrollIntoView({ block: 'center', behavior: 'smooth' });
    }
  }, [camposMarcados, pasoActual]);

  const invalidosDePaso = useCallback(
    (paso: number) => (camposPorPaso[paso] ?? []).filter(campo => erroresActuales[campo]),
    [camposPorPaso, erroresActuales],
  );

  /** Validates one step; shows its errors and focuses the first one. */
  const validarPaso = useCallback((paso: number): boolean => {
    const invalidos = invalidosDePaso(paso);
    setCamposMarcados(invalidos);
    if (invalidos.length === 0) return true;
    focoPendiente.current = invalidos[0];
    return false;
  }, [invalidosDePaso]);

  /** Validates every step; returns the first invalid step index, or -1 when all are valid. */
  const validarTodo = useCallback((): number => {
    const invalido = camposPorPaso.findIndex((_, paso) => invalidosDePaso(paso).length > 0);
    if (invalido === -1) setCamposMarcados([]);
    else validarPaso(invalido);
    return invalido;
  }, [camposPorPaso, invalidosDePaso, validarPaso]);

  const limpiar = useCallback(() => setCamposMarcados([]), []);

  return { errores, validarPaso, validarTodo, limpiar, hayErrores: Object.keys(errores).length > 0 };
}
