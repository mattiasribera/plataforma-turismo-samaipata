import { Suspense, lazy } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
const Login = lazy(() => import('./pages/Login').then(m => ({ default: m.Login })));
import { ProtectedRoute } from './components/ProtectedRoute';
import { ErrorBoundary } from './components/ErrorBoundary';
import { DemoWakeNotice } from './components/DemoWakeNotice';
import { useDemoWake } from './hooks/useDemoWake';
import { isDemoBuild } from './lib/demoWake';
const NoPermission = lazy(() => import('./pages/NoPermission').then(m => ({ default: m.NoPermission })));

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      refetchOnWindowFocus: false,
      retry: 1,
      staleTime: 30_000,
    },
  },
});
const ExecutiveDashboard = lazy(() => import('./pages/ExecutiveDashboard').then(m => ({ default: m.ExecutiveDashboard })));
const AtractivosList = lazy(() => import('./pages/AtractivosList').then(m => ({ default: m.AtractivosList })));
const AtractivoForm = lazy(() => import('./pages/AtractivoForm').then(m => ({ default: m.AtractivoForm })));
const DatosUtilesList = lazy(() => import('./pages/DatosUtilesList').then(m => ({ default: m.DatosUtilesList })));
const DatosUtilesForm = lazy(() => import('./pages/DatosUtilesForm').then(m => ({ default: m.DatosUtilesForm })));
const ServiciosPage = lazy(() => import('./pages/ServiciosPage').then(m => ({ default: m.ServiciosPage })));
const ServicioForm = lazy(() => import('./pages/ServicioForm').then(m => ({ default: m.ServicioForm })));
const CategoriasList = lazy(() => import('./pages/CategoriasList').then(m => ({ default: m.CategoriasList })));
const CategoriaForm = lazy(() => import('./pages/CategoriaForm').then(m => ({ default: m.CategoriaForm })));
const HealthDashboard = lazy(() => import('./pages/HealthDashboard').then(m => ({ default: m.HealthDashboard })));
const UsuariosPage = lazy(() => import('./pages/UsuariosPage').then(m => ({ default: m.UsuariosPage })));
const AuditoriaPage = lazy(() => import('./pages/AuditoriaPage').then(m => ({ default: m.AuditoriaPage })));
const EstadoPage = lazy(() => import('./pages/EstadoPage').then(m => ({ default: m.EstadoPage })));
const ContactosPage = lazy(() => import('./pages/ContactosPage').then(m => ({ default: m.ContactosPage })));
const AlertasPage = lazy(() => import('./pages/AlertasPage').then(m => ({ default: m.AlertasPage })));
const EmisionAlertas = lazy(() => import('./pages/EmisionAlertas').then(m => ({ default: m.EmisionAlertas })));
const ModeracionResenas = lazy(() => import('./pages/ModeracionResenas').then(m => ({ default: m.ModeracionResenas })));
const NoticiasList = lazy(() => import('./pages/NoticiasList').then(m => ({ default: m.NoticiasList })));
const NoticiaForm = lazy(() => import('./pages/NoticiaForm').then(m => ({ default: m.NoticiaForm })));
const ItinerariosList = lazy(() => import('./pages/ItinerariosList').then(m => ({ default: m.ItinerariosList })));
const ItinerarioForm = lazy(() => import('./pages/ItinerarioForm').then(m => ({ default: m.ItinerarioForm })));
const CarreteraAdmin = lazy(() => import('./pages/CarreteraAdmin').then(m => ({ default: m.CarreteraAdmin })));
const TramosEditor = lazy(() => import('./pages/TramosEditor').then(m => ({ default: m.TramosEditor })));
const IncidentesPage = lazy(() => import('./pages/IncidentesPage').then(m => ({ default: m.IncidentesPage })));
const MediaLibraryPage = lazy(() => import('./pages/MediaLibraryPage').then(m => ({ default: m.MediaLibraryPage })));
const PortalConfigPage = lazy(() => import('./pages/PortalConfigPage').then(m => ({ default: m.PortalConfigPage })));
const MonitoreoPage = lazy(() => import('./pages/MonitoreoPage').then(m => ({ default: m.MonitoreoPage })));
const BusquedasAnalytics = lazy(() => import('./pages/BusquedasAnalytics').then(m => ({ default: m.BusquedasAnalytics })));
import { Toaster } from 'sonner';

function PlainLoadingFallback() {
  return (
    <div className="flex items-center justify-center h-screen bg-slate-900">
      <div className="text-slate-400 animate-pulse text-sm">Cargando...</div>
    </div>
  );
}

/** Demo builds: during a cold start the shell shows the wake notice instead of the bare spinner text. */
function DemoLoadingFallback() {
  const { waking, notify } = useDemoWake();
  if (!waking || !notify) return <PlainLoadingFallback />;
  return (
    <div className="flex items-center justify-center h-screen bg-slate-900 p-8">
      <div className="w-full max-w-md">
        <DemoWakeNotice />
      </div>
    </div>
  );
}

function LoadingFallback() {
  return isDemoBuild ? <DemoLoadingFallback /> : <PlainLoadingFallback />;
}

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Suspense fallback={<LoadingFallback />}>
        <Routes>
          <Route path="/403" element={<NoPermission />} />

          <Route path="/login" element={<Login />} />
        
        {/* Rutas Protegidas */}
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<ExecutiveDashboard />} />
          
          <Route path="/atractivos" element={<AtractivosList />} />
          <Route path="/atractivos/nuevo" element={<AtractivoForm />} />
          <Route path="/atractivos/editar/:id" element={<AtractivoForm />} />
          
          <Route path="/servicios" element={<ServiciosPage />} />
          <Route path="/servicios/nuevo" element={<ServicioForm />} />
          <Route path="/servicios/editar/:id" element={<ServicioForm />} />
          
          <Route path="/datosutiles" element={<DatosUtilesList />} />
          <Route path="/datosutiles/nuevo" element={<DatosUtilesForm />} />
          <Route path="/datosutiles/editar/:id" element={<DatosUtilesForm />} />

          <Route path="/categorias" element={<CategoriasList />} />
          <Route path="/categorias/nueva" element={<CategoriaForm />} />
          <Route path="/categorias/editar/:id" element={<CategoriaForm />} />

          <Route path="/noticias" element={<NoticiasList />} />
          <Route path="/noticias/nueva" element={<NoticiaForm />} />
          <Route path="/noticias/editar/:id" element={<NoticiaForm />} />

          <Route path="/itinerarios" element={<ItinerariosList />} />
          <Route path="/itinerarios/nuevo" element={<ItinerarioForm />} />
          <Route path="/itinerarios/editar/:id" element={<ItinerarioForm />} />

          <Route path="/health" element={<HealthDashboard />} />
          <Route path="/monitoreo" element={<MonitoreoPage />} />
          <Route element={<ProtectedRoute requiredRoles={['SuperAdmin']} />}>
            <Route path="/usuarios" element={<UsuariosPage />} />
            <Route path="/auditoria" element={<AuditoriaPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredRoles={['SuperAdmin', 'Editor', 'JefeTransito']} />}>
            <Route path="/busquedas" element={<BusquedasAnalytics />} />
          </Route>

          {/* Alertas y Estado */}
          {/* Sprint 2: Alertas y Estado */}
          <Route path="/alertas" element={<AlertasPage />} />
          <Route path="/alertas/nueva" element={<AlertasPage />} />
          <Route path="/alertas/emision" element={<EmisionAlertas />} />
          <Route path="/estado" element={<EstadoPage />} />
          <Route path="/carretera" element={<CarreteraAdmin />} />
          <Route path="/carretera/editor" element={<TramosEditor />} />
          <Route path="/incidentes" element={<IncidentesPage />} />
          <Route path="/media" element={<MediaLibraryPage />} />
          <Route path="/config" element={<PortalConfigPage />} />

          {/* Pendientes para próximo sprint */}
          <Route path="/contactos" element={<ContactosPage />} />
          <Route path="/moderacion/resenas" element={<ModeracionResenas />} />
        </Route>

        <Route path="/datos-utiles" element={<Navigate to="/datosutiles" replace />} />
        <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
        <Toaster 
          richColors 
          position="top-right"
          toastOptions={{
            style: {
              borderRadius: '12px',
              padding: '12px 16px',
              fontSize: '14px',
              fontWeight: 500,
            },
          }}
          gap={8}
          visibleToasts={3}
          duration={4000}
        />
        </Suspense>
      </BrowserRouter>
    </QueryClientProvider>
  );
}

