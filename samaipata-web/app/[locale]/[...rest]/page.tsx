import { notFound } from 'next/navigation';

// Catch-all for unknown paths under a valid locale so that
// app/[locale]/not-found.tsx renders (localized) instead of the default 404.
export default function CatchAllPage() {
  notFound();
}
