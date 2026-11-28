import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { VitePWA } from 'vite-plugin-pwa'

// https://vite.dev/config/
export default defineConfig({
  server: {
    // Any Tailscale MagicDNS host (leading dot = subdomains).
    allowedHosts: ['.ts.net'],
  },
  build: {
    rollupOptions: {
      output: {
        manualChunks: {
          'vendor-react': ['react', 'react-dom'],
          'vendor-maps': ['maplibre-gl', 'react-map-gl/maplibre', 'maplibre-gl-draw'],
      },
      },
      onwarn(warning, warn) {
        // Silenciar avisos de dependencias circulares en node_modules
        if (warning.code === 'CIRCULAR_DEPENDENCY') return;
        // Silenciar warnings de comentarios en código generado
        if (warning.message?.includes('Circular dependency')) return;
        // Silenciar warnings de chunks muy grandes en producción
        if (warning.code === 'MODULE_CHUNK_SIZE_LIMIT') return;
        // Pasar el resto de warnings normalmente
        warn(warning);
      },
    },
    chunkSizeWarningLimit: 1000,
  },
  plugins: [react(), tailwindcss(), VitePWA({
    registerType: 'autoUpdate',
    includeAssets: ['favicon.ico', 'apple-touch-icon.png', 'mask-icon.svg', 'robots.txt'],
    manifest: {
      name: 'Samaipata Turismo',
      short_name: 'Samaipata',
      description: 'Portal turístico de Samaipata, Bolivia - Descubre lugares turísticos, servicios y experiencias únicas.',
      theme_color: '#059669',
      background_color: '#0f172a',
      display: 'standalone',
      orientation: 'portrait',
      scope: '/',
      start_url: '/',
      icons: [
        {
          src: 'pwa-192x192.png',
          sizes: '192x192',
          type: 'image/png',
          purpose: 'any maskable'
        },
        {
          src: 'pwa-512x512.png',
          sizes: '512x512',
          type: 'image/png',
          purpose: 'any maskable'
        }
      ],
      categories: ['travel', 'tourism', 'lifestyle'],
      lang: 'es-BO',
      dir: 'ltr'
    },
    workbox: {
      globPatterns: ['**/*.{js,css,html,ico,png,svg,woff2,webp}'],
      maximumFileSizeToCacheInBytes: 5 * 1024 * 1024, // 5MB
      runtimeCaching: [
        {
          urlPattern: /^https:\/\/.*\.tile\.openstreetmap\.org\/.*/i,
          handler: 'CacheFirst',
          options: {
            cacheName: 'osm-tiles-cache',
            expiration: {
              maxEntries: 500,
              maxAgeSeconds: 30 * 24 * 60 * 60 // 30 días
            },
            cacheableResponse: {
              statuses: [0, 200]
            }
          }
        },
        {
          urlPattern: /^https:\/\/res\.cloudinary\.com\/.*/i,
          handler: 'CacheFirst',
          options: {
            cacheName: 'cloudinary-images-cache',
            expiration: {
              maxEntries: 50,
              maxAgeSeconds: 30 * 24 * 60 * 60 // 30 días
            },
            cacheableResponse: {
              statuses: [0, 200]
            }
          }
        },
        {
          urlPattern: /^https:\/\/.*\.cloudinary\.com\/.*/i,
          handler: 'CacheFirst',
          options: {
            cacheName: 'cloudinary-all-cache',
            expiration: {
              maxEntries: 50,
              maxAgeSeconds: 30 * 24 * 60 * 60 // 30 días
            },
            cacheableResponse: {
              statuses: [0, 200]
            }
          }
        },
        {
          // Road status, legacy and v1 routes. GET only: writes are never cached.
          urlPattern: /\/api\/(v1\/)?carretera/i,
          method: 'GET',
          handler: 'NetworkFirst',
          options: {
            cacheName: 'api-carretera-cache',
            expiration: {
              maxEntries: 10,
              maxAgeSeconds: 60 // 1 minuto para el semáforo
            },
            networkTimeoutSeconds: 5
          }
        },
        {
          urlPattern: /\/api\/atractivos/i,
          handler: 'StaleWhileRevalidate',
          options: {
            cacheName: 'api-atractivos-cache',
            expiration: {
              maxEntries: 30,
              maxAgeSeconds: 5 * 60 // 5 minutos
            }
          }
        },
        {
          urlPattern: /\/api\/servicios/i,
          handler: 'StaleWhileRevalidate',
          options: {
            cacheName: 'api-servicios-cache',
            expiration: {
              maxEntries: 30,
              maxAgeSeconds: 5 * 60 // 5 minutos
            }
          }
        },
        {
          urlPattern: /\/api\/.*/i,
          handler: 'NetworkFirst',
          options: {
            cacheName: 'api-general-cache',
            expiration: {
              maxEntries: 50,
              maxAgeSeconds: 2 * 60 // 2 minutos
            },
            networkTimeoutSeconds: 10
          }
        },
        {
          urlPattern: /^https:\/\/fonts\.googleapis\.com\/.*/i,
          handler: 'CacheFirst',
          options: {
            cacheName: 'google-fonts-cache',
            expiration: {
              maxEntries: 10,
              maxAgeSeconds: 365 * 24 * 60 * 60 // 1 año
            }
          }
        },
        {
          urlPattern: /^https:\/\/fonts\.gstatic\.com\/.*/i,
          handler: 'CacheFirst',
          options: {
            cacheName: 'gstatic-fonts-cache',
            expiration: {
              maxEntries: 10,
              maxAgeSeconds: 365 * 24 * 60 * 60 // 1 año
            }
          }
        }
      ]
    }
  })],
})