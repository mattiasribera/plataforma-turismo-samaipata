import { Serwist, CacheFirst, NetworkFirst, StaleWhileRevalidate, ExpirationPlugin } from "serwist";

declare const self: ServiceWorkerGlobalScope;

// ── Tile cache name (referenced by message handlers) ────────────
const TILE_CACHE = "samaipata-map-tiles";

const serwist = new Serwist({
  precacheEntries: self.__SW_MANIFEST,
  skipWaiting: true,
  clientsClaim: true,
  navigationPreload: true,
  runtimeCaching: [
    // ESRI World Imagery tiles — SWR for fresh imagery
    {
      matcher: /^https:\/\/server\.arcgisonline\.com\/ArcGIS\/rest\/services\/World_Imagery\/MapServer\/tile\/.*/,
      handler: new StaleWhileRevalidate({
        cacheName: "esri-spatial-cache",
        plugins: [
          new ExpirationPlugin({ maxEntries: 200, maxAgeSeconds: 30 * 24 * 60 * 60 }),
        ],
      }),
    },
    // Carto basemaps — CacheFirst, tiles don't change often
    {
      matcher: /^https:\/\/.*basemaps\.cartocdn\.com\/.*/,
      handler: new CacheFirst({
        cacheName: "carto-tiles",
        plugins: [
          new ExpirationPlugin({ maxEntries: 500, maxAgeSeconds: 30 * 24 * 60 * 60 }),
        ],
      }),
    },
    // OSM tiles
    {
      matcher: /^https:\/\/.*\.tile\.openstreetmap\.org\/.*/,
      handler: new CacheFirst({
        cacheName: "osm-tiles",
        plugins: [
          new ExpirationPlugin({ maxEntries: 200, maxAgeSeconds: 30 * 24 * 60 * 60 }),
        ],
      }),
    },
    // OSM tiles (alt mirror)
    {
      matcher: /^https:\/\/.*\.openstreetmap\.de\/.*/,
      handler: new CacheFirst({
        cacheName: "osm-tiles-alt",
        plugins: [
          new ExpirationPlugin({ maxEntries: 200, maxAgeSeconds: 30 * 24 * 60 * 60 }),
        ],
      }),
    },
    // Cloudinary images — CacheFirst, immutables
    {
      matcher: /^https:\/\/res\.cloudinary\.com\/.*/,
      handler: new CacheFirst({
        cacheName: "cloudinary-images",
        plugins: [
          new ExpirationPlugin({ maxEntries: 500, maxAgeSeconds: 7 * 24 * 60 * 60 }),
        ],
      }),
    },
    // Carretera Status API — NetworkFirst (1h), timeout 10s
    {
      matcher: ({ url }: { url: URL }) =>
        url.pathname.includes("/carretera/estado") || url.pathname.includes("/carretera/incidentes"),
      handler: new NetworkFirst({
        cacheName: "carretera-status-cache",
        networkTimeoutSeconds: 10,
        plugins: [
          new ExpirationPlugin({ maxEntries: 20, maxAgeSeconds: 60 * 60 }),
        ],
      }),
    },
    // Clima API — NetworkFirst (30min), timeout 10s
    {
      matcher: ({ url }: { url: URL }) => url.pathname.includes("/clima/"),
      handler: new NetworkFirst({
        cacheName: "clima-cache",
        networkTimeoutSeconds: 10,
        plugins: [
          new ExpirationPlugin({ maxEntries: 10, maxAgeSeconds: 30 * 60 }),
        ],
      }),
    },
    // Public API GET (no auth/admin routes) — NetworkFirst, timeout 10s
    {
      matcher: ({ request, url }: { request: Request; url: URL }) => {
        const path = url.pathname;
        const isApiRoute = path.startsWith("/api/");
        const isAuthRoute = path.includes("/auth/");
        const isAdminRoute = path.includes("/admin/");
        const isGetRequest = request.method === "GET";
        return isApiRoute && isGetRequest && !isAuthRoute && !isAdminRoute;
      },
      handler: new NetworkFirst({
        cacheName: "api-public-cache",
        networkTimeoutSeconds: 10,
        plugins: [
          new ExpirationPlugin({ maxEntries: 100, maxAgeSeconds: 60 * 60 }),
        ],
      }),
    },
    // Google Fonts — CacheFirst (1 year)
    {
      matcher: /^https:\/\/fonts\.(googleapis|gstatic)\.com\/.*/,
      handler: new CacheFirst({
        cacheName: "google-fonts",
        plugins: [
          new ExpirationPlugin({ maxEntries: 30, maxAgeSeconds: 60 * 60 * 24 * 365 }),
        ],
      }),
    },
    // Static images — StaleWhileRevalidate
    {
      matcher: /\.(?:png|jpg|jpeg|webp|avif|gif|svg)$/,
      handler: new StaleWhileRevalidate({
        cacheName: "images-cache",
        plugins: [
          new ExpirationPlugin({ maxEntries: 500, maxAgeSeconds: 30 * 24 * 60 * 60 }),
        ],
      }),
    },
    // Next.js static assets — CacheFirst (30 days)
    {
      matcher: /\/_next\/static\/.*/,
      handler: new CacheFirst({
        cacheName: "static-scripts",
        plugins: [
          new ExpirationPlugin({ maxEntries: 100, maxAgeSeconds: 60 * 60 * 24 * 30 }),
        ],
      }),
    },
  ],
});

serwist.addEventListeners();

// ════════════════════════════════════════════════════════════════
//  CUSTOM MESSAGE HANDLERS
// ════════════════════════════════════════════════════════════════

self.addEventListener("message", (event: ExtendableMessageEvent) => {
  if (!event.data) return;

  // ── PRECACHE_IMAGES — download Cloudinary images ────────────
  if (event.data.type === "PRECACHE_IMAGES") {
    const urls: string[] = event.data.urls || [];
    const cacheName: string = event.data.cacheName || "samaipata-images-cache";
    if (!urls.length) return;

    event.waitUntil(
      caches.open(cacheName).then((cache) =>
        cache.keys().then((cached) => {
          const cachedUrls = new Set(cached.map((r) => r.url));
          const toFetch = urls.filter((url) => !cachedUrls.has(url));
          let fetched = 0;
          let failed = 0;

          return Promise.allSettled(
            toFetch.map((url) =>
              fetch(url, { mode: "cors" })
                .then((response) => {
                  if (response.ok) {
                    return cache.put(url, response).then(() => { fetched++; });
                  }
                  failed++;
                })
                .catch(() => { failed++; }),
            ),
          ).then(() => {
            if (event.source) {
              (event.source as Client).postMessage({
                type: "PRECACHE_IMAGES_DONE",
                fetched,
                failed,
                total: toFetch.length,
              });
            }
          });
        }),
      ),
    );
  }

  // ── PRECACHE_TILES — precache map tiles for offline zones ───
  if (event.data.type === "PRECACHE_TILES") {
    const tileUrls: string[] = event.data.urls || [];
    if (!tileUrls.length) return;

    event.waitUntil(
      caches.open(TILE_CACHE).then((cache) =>
        cache.keys().then((existing) => {
          const existingUrls = new Set(existing.map((r) => r.url));
          const toFetch = tileUrls.filter((u) => !existingUrls.has(u));
          let fetched = 0;
          let failed = 0;

          return Promise.allSettled(
            toFetch.map((url) =>
              fetch(url, { mode: "cors", signal: AbortSignal.timeout(15000) })
                .then((response) => {
                  if (response.ok) {
                    return cache.put(url, response.clone()).then(() => { fetched++; });
                  }
                  failed++;
                })
                .catch(() => { failed++; }),
            ),
          ).then(() => {
            if (event.source) {
              (event.source as Client).postMessage({
                type: "PRECACHE_TILES_DONE",
                fetched,
                failed,
                total: toFetch.length,
              });
            }
          });
        }),
      ),
    );
  }

  // ── CACHE_ROAD_STATUS — manually cache road status ──────────
  if (event.data.type === "CACHE_ROAD_STATUS") {
    const roadData = event.data.roadStatus;
    if (!roadData) return;

    event.waitUntil(
      caches.open("carretera-status-cache").then((cache) => {
        const response = new Response(JSON.stringify(roadData), {
          headers: {
            "Content-Type": "application/json",
            "X-Cache-Source": "indexeddb",
            "Cache-Control": "max-age=3600",
          },
        });
        return cache.put("/api/v1/carretera/estado", response);
      }),
    );
  }
});

// ════════════════════════════════════════════════════════════════
//  PUSH NOTIFICATIONS
// ════════════════════════════════════════════════════════════════

// ── Push Event — muestra la notificación ──────────────────────
self.addEventListener("push", (event: PushEvent) => {
  if (!event.data) return;

  let data: { title?: string; body?: string; nivel?: number; tag?: string; url?: string };
  try {
    data = event.data.json();
  } catch {
    data = { title: "Samaipata Turismo", body: event.data.text() };
  }

  const title = data.title || "Alerta Samaipata";
  const options: NotificationOptions = {
    body: data.body || "",
    icon: "/icons/icon-192x192.png",
    badge: "/icons/icon-192x192-maskable.png",
    tag: data.tag || "samaipata-alert",
    requireInteraction: (data.nivel || 0) >= 2,
    actions: [
      { action: "view", title: "🗺️ Ver mapa" },
      { action: "dismiss", title: "Cerrar" },
    ],
    data: {
      url: data.url || "/estado-carretera",
      nivel: data.nivel || 1,
      timestamp: Date.now(),
    },
  };

  event.waitUntil(self.registration.showNotification(title, options));
});

// ── Notification Click — abre/enfoca la pestaña ──────────────
self.addEventListener("notificationclick", (event: NotificationEvent) => {
  event.notification.close();

  if (event.action === "dismiss") return;

  const url = (event.notification.data as Record<string, unknown>)?.url || "/estado-carretera";

  event.waitUntil(
    clients.matchAll({ type: "window", includeUncontrolled: true }).then((windowClients) => {
      for (const client of windowClients) {
        if ((client as WindowClient).url.includes(url as string) && "focus" in client) {
          return (client as WindowClient).focus();
        }
      }
      return clients.openWindow(url as string);
    }),
  );
});

// ── Notification Close — logging opcional ─────────────────────
self.addEventListener("notificationclose", (event: NotificationEvent) => {
  if (event.notification.data) {
    console.log("[SW] Notification dismissed:", (event.notification.data as Record<string, unknown>).tag);
  }
});
