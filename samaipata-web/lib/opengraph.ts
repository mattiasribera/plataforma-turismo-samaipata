export function getCloudinaryOgImage(url: string | undefined | null, width = 1200, height = 630): string {
  if (!url) return '/images/og-default.jpg';
  
  if (url.includes('res.cloudinary.com')) {
    const parts = url.split('/upload/');
    if (parts.length === 2) {
      return `${parts[0]}/upload/w_${width},h_${height},c_fill,q_auto,f_auto/${parts[1]}`;
    }
  }
  
  return url;
}

function findPrincipalImage(entity: { imagenUrl?: string | null; galeria?: string[]; imagenes?: Array<{ esPrincipal?: boolean; url?: string }> }): string | null {
  if (entity.imagenUrl) return entity.imagenUrl;
  if (Array.isArray(entity.galeria) && entity.galeria.length > 0) return entity.galeria[0] ?? null;
  if (Array.isArray(entity.imagenes) && entity.imagenes.length > 0) {
    const principal = entity.imagenes.find((i) => i.esPrincipal);
    if (principal?.url) return principal.url;
    return entity.imagenes[0]?.url ?? null;
  }
  return null;
}

export function getAtractivoOgImage(atractivo: Parameters<typeof findPrincipalImage>[0] | null | undefined): string {
  if (!atractivo) return '/images/og-default.jpg';
  return getCloudinaryOgImage(findPrincipalImage(atractivo));
}

export function getServicioOgImage(servicio: Parameters<typeof findPrincipalImage>[0] | null | undefined): string {
  if (!servicio) return '/images/og-default.jpg';
  return getCloudinaryOgImage(findPrincipalImage(servicio));
}

export function getTwitterOgImage(url: string | undefined | null): string {
  return getCloudinaryOgImage(url, 1200, 675);
}
