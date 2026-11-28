import api from './api-client';
import { db } from './indexeddb';
import { OfflineBundle } from '@/types';

const SW_CACHE_NAME = 'samaipata-images-cache';

/**
 * Fetch a bundle from the API, save it to IndexedDB,
 * and tell the Service Worker to precache the images.
 */
export async function fetchAndStoreBundle(zona: string): Promise<OfflineBundle> {
  const response = await api.get<OfflineBundle>(`/offline/bundle/${zona}`);
  const bundle = response.data;

  await db.saveBundle(bundle);

  if (bundle.imagenesPrecache.length > 0) {
    notifyServiceWorkerPrecache(bundle.imagenesPrecache);
  }

  return bundle;
}

/**
 * Read a previously stored bundle from IndexedDB.
 */
export async function getCachedBundle(zona: string): Promise<OfflineBundle | undefined> {
  return db.getBundle(zona);
}

/**
 * Delete a cached bundle from IndexedDB.
 */
export async function deleteCachedBundle(zona: string): Promise<void> {
  return db.deleteBundle(zona);
}

/**
 * Send a message to the Service Worker asking it to
 * download and cache every image URL in the background.
 */
function notifyServiceWorkerPrecache(urls: string[]): void {
  if (!('serviceWorker' in navigator)) return;

  navigator.serviceWorker.ready.then(() => {
    const controller = navigator.serviceWorker.controller;
    if (!controller) return;

    controller.postMessage({
      type: 'PRECACHE_IMAGES',
      cacheName: SW_CACHE_NAME,
      urls,
    });
  }).catch(() => {
    // SW not ready — images will be cached on next visit
  });
}

export { SW_CACHE_NAME };
