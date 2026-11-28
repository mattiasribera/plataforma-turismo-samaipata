import { useEffect, useCallback } from 'react';

const DRAFT_PREFIX = 'sai_draft_';

export function useFormDraft<T extends Record<string, unknown>>(key: string, formState: T, isNew: boolean) {
  const draftKey = `${DRAFT_PREFIX}${key}`;

  useEffect(() => {
    const draft = localStorage.getItem(draftKey);
    if (!draft || !isNew) return;

    try {
      const parsed = JSON.parse(draft);
      const entries = Object.entries(parsed).filter(([, v]) => v !== undefined && v !== null && v !== '');
      if (entries.length > 0 && confirm(`Hay un borrador sin guardar para "${key}". ¿Restaurarlo?`)) {
        Object.assign(formState, parsed);
      } else {
        localStorage.removeItem(draftKey);
      }
    } catch {
      localStorage.removeItem(draftKey);
    }
  }, []);

  const saveDraft = useCallback(() => {
    localStorage.setItem(draftKey, JSON.stringify(formState));
  }, [draftKey, formState]);

  const clearDraft = useCallback(() => {
    localStorage.removeItem(draftKey);
  }, [draftKey]);

  return { saveDraft, clearDraft };
}
