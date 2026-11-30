# 🏔️ SamaipataTurismo — Portal Turístico

> Portal web público para promover el turismo en Samaipata, Bolivia.
> Construido con Next.js 14, App Router, Tailwind v4, MapLibre GL.

## 🎯 Propósito

Este es el **frontend público** del ecosistema SamaipataTurismo. Está diseñado para:

- **Atraer turistas** mostrando la riqueza natural, cultural y gastronómica de Samaipata
- **Informar en tiempo real** el estado de la carretera Samaipata–Santa Cruz (RN7)
- **Facilitar el viaje** con mapas interactivos, reseñas y contenido offline (PWA)
- **Conectar** a visitantes con la comunidad local (hospedaje, gastronomía, guías)

## ✨ Características

- 🗺️ **Mapa interactivo** con atractivos, servicios, y estado de carretera
- 🛣️ **Estado RN7 en tiempo real** — derrumbes, bloqueos, tramos cerrados (SignalR + API ABC)
- ⭐ **Reseñas de turistas** con moderación desde el panel admin
- 🌐 **Multilenguaje**: Español, Inglés, Portugués (next-intl)
- 📱 **PWA** — instalable, offline, caché inteligente
- 🏠 **Server Components** por defecto (SSR para SEO), Client solo donde hay interacción
- 🎨 **Modo oscuro/claro**, glassmorphism, responsive
- 🔍 **SEO completo** con Open Graph, JSON-LD, sitemap dinámico

## 🧭 Rutas principales

| Ruta | Descripción |
|------|-------------|
| `/` | Landing page con atractivos destacados |
| `/atractivos` | Catálogo completo de lugares turísticos |
| `/atractivos/[slug]` | Detalle de atractivo con galería y reseñas |
| `/servicios` | Hospedaje, gastronomía, guías |
| `/servicios/[slug]` | Detalle de servicio |
| `/mapa` | Mapa interactivo con capas (RN7, atractivos, incidentes) |
| `/mi-viaje` | Planificador de itinerarios |
| `/noticias` | Novedades y eventos |

## 🛠️ Stack

| Tecnología | Versión | Uso |
|------------|---------|-----|
| Next.js | 14.2 | Framework App Router |
| React | 18.x | UI |
| TypeScript | 5.9 | Tipado |
| Tailwind CSS | 4 | Estilos |
| MapLibre GL | 4.x | Mapas |
| next-intl | 3.x | Internacionalización |
| Framer Motion | 11.x | Animaciones |
| PWA (serwist) | — | Service worker + offline |

## 🚀 Desarrollo local

```bash
# Puerto 3000 (espera API en localhost:50629)
npm run dev

# Build production
npm run build

# Tests E2E
npx playwright test
```

## 🔗 Dependencias

- API: `Samaipata.API` (.NET 8, puerto 50629)
- Admin: `Samaipata.Admin` (Vite + React 19, puerto 5173)
- DB: PostgreSQL 17 + PostGIS

## 📦 Despliegue

- **Vercel**: `vercel --prod` (frontend)
- **Demo pública**: `vercel.json` compila con `NEXT_PUBLIC_DEMO_MODE=true`. Solo en ese build, la primera carga de cualquier página hace un `GET /api/health` (sin esperar respuesta ni mostrar errores) para despertar la API gratuita de Render. Sin esa variable el comportamiento no cambia.
- **Docker**: `docker compose -f docker-compose.dev.yml --profile dev up -d`
