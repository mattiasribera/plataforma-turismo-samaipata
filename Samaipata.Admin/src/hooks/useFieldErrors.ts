import { useMemo } from 'react';
import type { ApiErrorResponse } from '../types';

export interface FieldErrors {
  getFieldError(field: string): string | undefined;
  hasError(field: string): boolean;
  allErrors: Record<string, string[]>;
  globalError: string | undefined;
  any: boolean;
}

export function useFieldErrors(apiError?: ApiErrorResponse | null): FieldErrors {
  return useMemo(() => {
    const allErrors = apiError?.errors ?? {};
    const globalError = apiError?.title;

    return {
      getFieldError(field: string): string | undefined {
        const msgs = allErrors[field];
        if (msgs && msgs.length > 0) return msgs[0];
        const camel = field.charAt(0).toLowerCase() + field.slice(1);
        const altMsgs = allErrors[camel];
        return altMsgs?.[0];
      },
      hasError(field: string): boolean {
        return this.getFieldError(field) !== undefined;
      },
      allErrors,
      globalError,
      any: Object.keys(allErrors).length > 0,
    };
  }, [apiError]);
}
