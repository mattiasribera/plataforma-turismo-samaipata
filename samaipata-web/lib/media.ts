/**
 * Centralized Media Utility
 * Handles URL normalization and fallback logic for images across the application.
 * Uses API_INTERNAL_URL in SSR context (Docker internal DNS) for server-side fetches.
 */

export const getApiBaseUrl = (): string => {
  const url = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '/api';
  return url.replace(/\/$/, '');
};

export const getServerBaseUrl = (): string => {
  const url = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '/api';
  return url.replace(/\/api$/, '').replace(/\/$/, '');
};

/**
 * Normalizes an image path to a full URL, handling both remote and local paths.
 * @param path The partial path or full URL of the image
 * @param options Optimization options (like thumbnail)
 */
export const getMediaUrl = (
  path: string | null | undefined, 
  options: { isThumbnail?: boolean } = {}
): string => {
  try {
    if (!path) return '';
    
    // Case: Truncated Unsplash IDs starting with "photo-"
    if (path.startsWith('photo-')) {
      return `https://images.unsplash.com/${path}`;
    }
    
    // If it's already a full URL (remote or correctly absolute), return it
    if (path.startsWith('http') || path.includes('unsplash.com') || path.includes('cloudinary.com')) {
      if (path.startsWith('http')) return path;
      if (path.includes('unsplash.com')) return `https://${path.replace(/^https?:\/\//, '')}`;
    }

    const serverBase = getServerBaseUrl();
    if (!serverBase) return path; // fallback: return raw path if base is empty

    let cleanPath = path.startsWith('/') ? path.substring(1) : path;

    // Ensure 'uploads/' prefix if missing for local paths
    if (!cleanPath.includes('/') && !cleanPath.includes('uploads/')) {
      cleanPath = `uploads/${cleanPath}`;
    }

    // Handle transformations (thumbnails)
    if (options.isThumbnail && cleanPath.includes('uploads/') && !cleanPath.includes('uploads/thumbs/')) {
      cleanPath = cleanPath.replace('uploads/', 'uploads/thumbs/');
    }

    return `${serverBase}/${cleanPath}`;
  } catch {
    return path || '';
  }
};

/**
 * Generates a deterministic local placeholder image path based on a seed string.
 */
export const getLocalPlaceholder = (seed: string): string => {
  let hash = 0;
  for (let i = 0; i < seed.length; i++) {
    hash = seed.charCodeAt(i) + ((hash << 5) - hash);
  }
  const index = (Math.abs(hash) % 5) + 1;
  return `/images/placeholders/p${index}.jpg`;
};

/**
 * Generates a Picsum fallback URL for extreme cases.
 */
export const getPicsumFallback = (seed: string): string => {
  const safeSeed = seed.replace(/\s+/g, '-').toLowerCase().slice(0, 30);
  return `https://picsum.photos/seed/${safeSeed}/800/600`;
};

export const getCloudinaryOptimizedUrl = (
  url: string,
  options: { width?: number; height?: number; quality?: string } = {}
): string => {
  if (!url.includes('res.cloudinary.com')) return url;
  
  const { width, height } = options;
  const transforms: string[] = [];
  if (width) transforms.push(`w_${width}`);
  if (height) transforms.push(`h_${height}`);
  transforms.push('c_fill');
  transforms.push('f_webp');
  transforms.push('q_auto');
  
  const uploadIndex = url.indexOf('/upload/');
  if (uploadIndex === -1) return url;
  
  const before = url.substring(0, uploadIndex + '/upload/'.length);
  const after = url.substring(uploadIndex + '/upload/'.length);
  
  return `${before}${transforms.join(',')}/${after}`;
};
