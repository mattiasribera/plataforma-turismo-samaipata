# 🏔️ SamaipataTurismo

> Plataforma digital para la **promoción turística de Samaipata, Bolivia** — patrimonio de la humanidad por la UNESCO, hogar de El Fuerte, el petroglifo más grande del mundo.
>
> **Proyecto independiente** de promoción turística para Samaipata. Creado para turistas, pobladores y operadores turísticos; no está afiliado a la Alcaldía Municipal de Samaipata.

> **Demo en vivo:** portal [samaipata-demo.vercel.app](https://samaipata-demo.vercel.app) · panel [samaipata-demo-admin.vercel.app](https://samaipata-demo-admin.vercel.app) (usuario `admin@test.com`, contraseña `admin123`).
> Datos de demostración: los negocios, reseñas y autores son inventados. La primera carga puede tardar ~1 minuto porque la API gratuita se duerme cuando no se usa.

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/en-us/)
[![Next.js 15](https://img.shields.io/badge/Next.js-15-black?logo=next.js&logoColor=white)](https://nextjs.org/)
[![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![PostGIS](https://img.shields.io/badge/PostGIS-enabled-88B04B?logo=postgresql&logoColor=white)](https://postgis.net/)
[![Docker](https://img.shields.io/badge/Docker-ready-2496ED?logo=docker&logoColor=white)](https://www.docker.com/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.6-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![Tailwind 4](https://img.shields.io/badge/Tailwind-4.0-38B2AC?logo=tailwind-css&logoColor=white)](https://tailwindcss.com/)
[![Tested with Playwright](https://img.shields.io/badge/Tested_with-Playwright-2EAD33?logo=playwright&logoColor=white)](https://playwright.dev/)
[![Licencia: todos los derechos reservados](https://img.shields.io/badge/Licencia-todos_los_derechos_reservados-lightgrey.svg)](LICENSE)

---

## 📋 Descripción

**¿Qué es SamaipataTurismo?**  
Un ecosistema digital completo que conecta a turistas con Samaipata, y al municipio con los turistas.

### Para el turista (samaipata-web)
- Descubrir atractivos, servicios, hospedaje y gastronomía
- Consultar **en tiempo real** el estado de la carretera Samaipata–Santa Cruz (RN7)
- Leer reseñas de otros viajeros y dejar las propias
- Planificar itinerarios, guardar favoritos, usar offline (PWA)

### Para la alcaldía (Samaipata.Admin)
- Panel con roles: SuperAdmin, Editor, Viewer
- Moderar reseñas, contenido y reportes
- Gestionar el mapa de incidentes de carretera
- Visualizar estadísticas de interacciones

---

## 🏛️ Arquitectura

### Proyectos

| Proyecto | Tecnología | Función |
|----------|-----------|---------|
| **Samaipata.API** | .NET 8, CQRS/MediatR, EF Core, SignalR | API REST + WebSockets + JWT |
| **samaipata-web** | Next.js 15, MapLibre, PWA | Portal público turístico |
| **Samaipata.Admin** | React 19, Zustand, shadcn/ui | Panel de administración municipal |
| **Samaipata.Core** | .NET 8 | Entidades compartidas, DTOs, Commands |
| **Samaipata.Infrastructure** | .NET 8, Npgsql | DbContext, migraciones, configuraciones |
| **Samaipata.Tests** | xUnit, FluentAssertions | Tests unitarios (48 tests) |

### Stack técnico

```
Frontend Web (Next.js 15) ──HTTP──┐
Frontend Admin (React 19) ──HTTP──┤── Samaipata.API (.NET 8) ──EF Core── PostgreSQL 17 + PostGIS
                                   │       │
                                   └── SignalR ── Estado carretera en tiempo real
```

### Características clave

| Característica | Estado | Detalle |
|---------------|--------|---------|
| 🗺️ Mapa interactivo | ✅ | MapLibre GL con capas: atractivos, RN7, incidentes |
| 🛣️ Carretera RN7 tiempo real | ✅ | SignalR + API ABC Bolivia — derrumbes, bloqueos, tramos |
| ⭐ Reseñas con moderación | ✅ | Los turistas escriben, el admin modera |
| 🌐 i18n | ✅ | Español, Inglés, Portugués |
| 📱 PWA offline | ✅ | Service worker con caché inteligente |
| 🎨 Dark/light mode | ✅ | Responsive, glassmorphism |
| 🔒 Autenticación JWT | ✅ | Roles: SuperAdmin, Editor, Viewer |
| 🗄️ PostGIS espacial | ✅ | Índices GIST, geometrías, queries espaciales |
| ☁️ Cloudinary CDN | ✅ | Imágenes optimizadas |
| 🧪 Tests | ✅ | 48 unit tests + E2E con Playwright |

---

## 🚀 Inicio rápido

### Requisitos
- Docker + Docker Compose
- Git

### 1. Clonar y configurar

```bash
git clone https://github.com/mattiasribera/SamaipataTurismo.git
cd SamaipataTurismo
cp .env.example .env
# Editar .env con credenciales (Cloudinary opcional para empezar)
```

### 2. Levantar entorno

```bash
docker compose -f docker-compose.dev.yml --profile dev up -d
```

### 3. Acceder

| Servicio | Puerto | URL |
|----------|--------|-----|
| 🌐 Portal Turista | 3000 | http://localhost:3000 |
| 🛡️ Panel Admin | 5173 | http://localhost:5173 |
| 🔌 API REST | 50629 | http://localhost:50629 |
| 🗄️ PostgreSQL | 5432 | localhost:5432 |
| 📊 pgAdmin | 5050 | http://localhost:5050 |

### Credenciales de prueba

- **SuperAdmin:** `admin@test.com` / `admin123`

---

## 📁 Estructura del proyecto

```
SamaipataTurismo/
├── Samaipata.API/                 # Backend .NET 8
│   ├── Controllers/               # Endpoints REST + SignalR Hubs
│   ├── Handlers/                  # CQRS Commands/Queries (MediatR)
│   ├── Services/                  # Lógica de negocio
│   ├── Middleware/                # JWT, CORS, Exception handling
│   └── DTOs/                     # Data Transfer Objects
├── Samaipata.Core/                # Entidades + Commands + DTOs compartidos
├── Samaipata.Infrastructure/      # EF Core DbContext + Migraciones + Seed
├── Samaipata.Tests/               # 48 tests unitarios (xUnit)
├── samaipata-web/                 # Portal público Next.js 14
│   ├── app/[locale]/              # Rutas i18n (es, en, pt)
│   └── components/                # UI components (Server + Client)
├── Samaipata.Admin/               # Panel admin (React 19 + Vite 7)
│   ├── src/pages/                 # Dashboard, Usuarios, Contenido
│   └── src/components/            # shadcn/ui + custom components
└── scripts/                       # dev-lan.sh, test-runner.sh
```

---

## 🧪 Testing

```bash
# Backend (48 tests)
cd Samaipata.Tests && dotnet test

# Frontend E2E
cd samaipata-web
npx playwright test
npx playwright test --ui        # UI interactiva
npx playwright test --headed    # Modo visible
```

## 📡 API — Endpoints principales

| Método | Endpoint | Descripción | Auth |
|--------|----------|-------------|------|
| `GET` | `/api/health` | Health check | — |
| `GET` | `/api/atractivos` | Lista de atractivos | — |
| `GET` | `/api/atractivos/{id}` | Detalle de atractivo | — |
| `GET` | `/api/atractivos/{id}/resenas` | Reseñas de un atractivo | — |
| `GET` | `/api/carretera` | Estado RN7 en tiempo real | — |
| `GET` | `/api/v1/carretera/summary` | Resumen carretera v1 | — |
| `GET` | `/api/servicios?categoria=hospedaje` | Servicios filtrados | — |
| `POST` | `/api/auth/login` | Inicio de sesión (admin) | — |
| `POST` | `/api/auth/change-password` | Cambiar contraseña | JWT |
| `GET` | `/api/admin/usuarios` | Listar usuarios | SuperAdmin |
| `GET` | `/api/resenas` | Listar reseñas (admin) | Editor+ |
| `PATCH` | `/api/resenas/{id}` | Aprobar/ocultar reseña | Editor+ |
| `DELETE` | `/api/resenas/{id}` | Soft delete reseña | Editor+ |
| `GET` | `/api/noticias/publicas` | Noticias publicadas | — |
| `GET` | `/api/admin/reportes` | Reportes y estadísticas | Viewer+ |

### WebSockets (SignalR)

| Hub | Eventos | Descripción |
|-----|---------|-------------|
| `/hubs/live` | `CarreteraActualizada`, `NuevoIncidente` | Alertas en tiempo real |
| `/hubs/carretera` | `IncidenteCreado`, `TramoActualizado` | Estado de ruta RN7 |

---

## 🏙️ Producción

| Servicio | URL |
|----------|-----|
| 🌐 Portal Turista | https://www.visita-samaipata.me |
| 🔌 API | https://api.visita-samaipata.me |
| 🛡️ Admin Panel | https://samaipata-admin.pages.dev |

---

## 🤝 Contribuir

1. Fork el repositorio
2. Crea tu rama (`git checkout -b feature/lo-que-sea`)
3. Commit (`git commit -m 'feat: ...'`)
4. Push (`git push origin feature/lo-que-sea`)
5. Abre un Pull Request

Lee la guía completa en [CONTRIBUTING.md](CONTRIBUTING.md).

---

## 📄 Licencia

© 2026 [Mattias Ribera Rojas](https://github.com/mattiasribera). Todos los derechos reservados: el código se publica solo para consulta. Ver [LICENSE](LICENSE).

**Samaipata, Bolivia** 🇧🇴

---

> 🏔️ *"La magia de Samaipata continúa en la calidez de su gente y la belleza de sus valles."*
