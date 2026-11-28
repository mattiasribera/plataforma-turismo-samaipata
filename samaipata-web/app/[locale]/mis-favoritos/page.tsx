import { Metadata } from 'next';
import FavoritosClient from './FavoritosClient';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export const metadata: Metadata = {
  title: 'Mis Favoritos | Samaipata Turismo',
  description: 'Tu lista personalizada de atractivos turísticos favoritos en Samaipata.',
  openGraph: {
    title: 'Mis Favoritos | Samaipata Turismo',
    url: `${siteUrl}/mis-favoritos`,
  },
  alternates: {
    canonical: `${siteUrl}/mis-favoritos`,
  },
};

export default function FavoritosPage() {
  return <FavoritosClient />;
}
