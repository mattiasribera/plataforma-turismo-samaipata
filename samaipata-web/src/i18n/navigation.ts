import { createNavigation } from 'next-intl/navigation';
import { routing } from './routing';

// Locale-aware navigation APIs: `Link`, `redirect`, etc. prefix internal paths
// with the active locale (e.g. href="/mapa" renders as "/en/mapa").
export const { Link, redirect, usePathname, useRouter, getPathname } = createNavigation(routing);
