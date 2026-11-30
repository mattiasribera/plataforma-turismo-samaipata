# 🛡️ SamaipataTurismo — Panel de Administración

> Panel administrativo del portal turístico de Samaipata.
> Construido con React 19, Vite 7, Zustand, shadcn/ui, Tailwind v4.

## 🎯 Propósito

El panel admin es el **centro de control** del ecosistema SamaipataTurismo. Permite al municipio:

- **Moderar contenido** del portal turístico (atractivos, servicios, noticias, reseñas)
- **Gestionar el mapa** (incidentes de carretera, alertas, puntos de interés)
- **Visualizar reportes** de interacciones y turistas
- **Control de roles y usuarios** del sistema

## 👥 Roles (RBAC)

| Rol | Permisos |
|-----|----------|
| **SuperAdmin** | Acceso total — usuarios, contenido, reportes, configuración |
| **Editor** | CRUD de contenido (atractivos, servicios, noticias) + moderar reseñas |
| **Viewer** | Solo lectura — dashboards y reportes |

## 🧭 Páginas

| Ruta | Rol mínimo | Descripción |
|------|-----------|-------------|
| `/` | Viewer | Dashboard ejecutivo con KPIs |
| `/usuarios` | SuperAdmin | Gestión de usuarios del sistema |
| `/atractivos` | Editor | CRUD de atractivos turísticos |
| `/servicios` | Editor | CRUD de servicios (hospedaje, gastronomía) |
| `/noticias` | Editor | Gestión de novedades y eventos |
| `/resenas` | Editor | Moderación de reseñas de turistas |
| `/reportes` | Viewer | Reportes y estadísticas |
| `/configuracion` | SuperAdmin | Configuración del sistema |

## 🛠️ Stack

| Tecnología | Versión | Uso |
|------------|---------|-----|
| React | 19 | UI |
| Vite | 7 | Build |
| TypeScript | 5.x | Tipado |
| Zustand | 5 | Estado global |
| @tanstack/react-query | 5 | Server state |
| shadcn/ui | — | Componentes |
| Tailwind CSS | 4 | Estilos |
| Axios | — | HTTP client |

## 🚀 Desarrollo local

```bash
npm run dev        # Puerto 5173
npm run build      # Build production
npx tsc --noEmit   # Type check
```

## 🔗 Dependencias

- API: `Samaipata.API` (.NET 8, puerto 50629)
- Portal: `samaipata-web` (Next.js 14, puerto 3000)
- DB: PostgreSQL 17 + PostGIS

## 📦 Despliegue

- **Cloudflare Pages**: `npm run build && wrangler pages deploy dist/`
- **Docker**: incluido en `docker-compose.dev.yml`
- **Demo pública (Vercel)**: `vercel.json` compila con `VITE_DEMO_MODE=true`. Solo en ese build, la primera carga hace un `GET /api/health` para despertar la API gratuita de Render, y la consulta cada 3 s (hasta 2 min). Si la API tarda más de 1,5 s, la pantalla de carga y el login muestran un aviso con cuenta regresiva; el ingreso se habilita cuando responde. Sin esa variable el comportamiento no cambia.
