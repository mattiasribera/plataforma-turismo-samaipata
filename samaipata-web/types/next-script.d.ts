import type { ReactNode } from 'react';

declare module 'next/script' {
  interface ScriptProps {
    children?: ReactNode;
    src?: string;
  }
}
