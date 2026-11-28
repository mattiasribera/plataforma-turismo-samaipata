export function getThumbnailUrl(url: string, width = 200, height = 200): string {
  if (!url) return '';
  
  if (url.includes('cloudinary.com')) {
    const uploadIndex = url.indexOf('/upload/');
    if (uploadIndex !== -1) {
      return url.slice(0, uploadIndex + 8) + `c_thumb,w_${width},h_${height},g_auto/` + url.slice(uploadIndex + 8);
    }
  }
  
  return url;
}

export function getOptimizedUrl(url: string, width = 800, quality = 'auto'): string {
  if (!url) return '';
  
  if (url.includes('cloudinary.com')) {
    const uploadIndex = url.indexOf('/upload/');
    if (uploadIndex !== -1) {
      return url.slice(0, uploadIndex + 8) + `c_limit,w_${width},q_${quality},f_auto/` + url.slice(uploadIndex + 8);
    }
  }
  
  return url;
}

export function extractPublicId(url: string): string {
  if (!url || !url.includes('cloudinary.com')) return '';
  
  const uploadIndex = url.indexOf('/upload/');
  if (uploadIndex === -1) return '';
  
  const afterUpload = url.slice(uploadIndex + 8);
  const parts = afterUpload.split('/');
  const versionAndRest = parts[0];
  
  if (/^v\d+/.test(versionAndRest)) {
    return parts.slice(1).join('/');
  }
  
  return afterUpload;
}