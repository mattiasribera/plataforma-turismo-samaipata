import {
  Home, MapPin, Coffee, FileText, LogOut, Menu, Tags, Activity,
  Shield, ClipboardList, User, ChevronDown, AlertTriangle,
  Phone, RefreshCw, ChevronRight, Eye, EyeOff, MessageSquare, Zap, Route, ShieldAlert, Image, Settings, Monitor, Newspaper, X, BarChart3
} from 'lucide-react';
import { useState, useEffect, useRef, useSyncExternalStore } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { api } from '../services/api-client';
import { useAuthStore } from '../lib/api/useAuthStore';
import { ErrorBoundary } from './ErrorBoundary';
import { AnimatePresence, motion } from 'framer-motion';

// ── Tipos ──────────────────────────────────────────────────────
interface LayoutProps {
  children: React.ReactNode;
}

interface MenuItem {
  icon: React.ElementType;
  label: string;
  path: string;
  simple?: boolean;  // true = siempre visible en modo simple
  advanced?: boolean; // true = solo visible en modo avanzado
  roles?: string[];   // si se define, solo esos roles ven la opción
}

const FOCUS_RING = 'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-emerald-500 focus-visible:ring-offset-2 focus-visible:ring-offset-slate-950';

// Tailwind `md` breakpoint: the sidebar is static at/above it, an off-canvas drawer below.
const DESKTOP_QUERY = '(min-width: 768px)';

function subscribeDesktop(onChange: () => void) {
  const mql = window.matchMedia(DESKTOP_QUERY);
  mql.addEventListener('change', onChange);
  return () => mql.removeEventListener('change', onChange);
}

function useIsDesktop(): boolean {
  return useSyncExternalStore(subscribeDesktop, () => window.matchMedia(DESKTOP_QUERY).matches, () => true);
}

const ROLE_COLORS: Record<string, string> = {
  SuperAdmin: 'bg-purple-500/20 text-purple-300 border-purple-500/30',
  Editor: 'bg-blue-500/20 text-blue-300 border-blue-500/30',
  Viewer: 'bg-slate-500/20 text-slate-300 border-slate-500/30',
};

// ── Items del Menú ─────────────────────────────────────────────
const MENU_ITEMS: MenuItem[] = [
  // ── Modo Simple (siempre visibles) ──
  { icon: Home,          label: 'Inicio',       path: '/',              simple: true },
  { icon: MapPin,        label: 'Atractivos',   path: '/atractivos',    simple: true },
  { icon: Coffee,        label: 'Servicios',    path: '/servicios',     simple: true },
  { icon: AlertTriangle, label: 'Alertas',      path: '/alertas',       simple: true },
  { icon: Route,         label: 'Carretera',    path: '/carretera',      simple: true },
  { icon: Route,         label: 'Editor Tramos', path: '/carretera/editor', simple: true, roles: ['SuperAdmin', 'JefeTransito'] },
  { icon: Phone,         label: 'Contactos',    path: '/contactos',     simple: true },
  { icon: RefreshCw,     label: 'Estados',      path: '/estado',        simple: true },
  { icon: Newspaper,     label: 'Noticias',     path: '/noticias',      simple: true },
  { icon: Route,         label: 'Itinerarios',  path: '/itinerarios',   simple: true, roles: ['SuperAdmin', 'Editor'] },
  { icon: Image,         label: 'Medios',       path: '/media',         simple: true },

  // ── Modo Avanzado ──
  { icon: FileText,      label: 'Datos Útiles', path: '/datosutiles',   advanced: true },
  { icon: Tags,          label: 'Categorías',   path: '/categorias',    advanced: true },
  { icon: Shield,        label: 'Usuarios',     path: '/usuarios',      advanced: true },
  { icon: Activity,      label: 'Salud',        path: '/health',        advanced: true },
  { icon: Monitor,       label: 'Monitoreo',    path: '/monitoreo',     advanced: true },
  { icon: BarChart3,     label: 'Analítica',    path: '/busquedas',     advanced: true, roles: ['SuperAdmin', 'Editor', 'JefeTransito'] },
  { icon: ClipboardList, label: 'Auditoría',    path: '/auditoria',     advanced: true },
  { icon: MessageSquare, label: 'Reseñas',      path: '/moderacion/resenas', advanced: true },
  { icon: Zap,           label: 'Emitir Alerta', path: '/alertas/emision',   advanced: true },
  { icon: ShieldAlert,  label: 'Incidentes',    path: '/incidentes',        advanced: true },
  { icon: Settings,    label: 'Configuración', path: '/config',              advanced: true },
];

// ════════════════════════════════════════════════════════════════
// LAYOUT PRINCIPAL
// ════════════════════════════════════════════════════════════════
export function Layout({ children }: LayoutProps) {
  const location = useLocation();

  // ── Estado ─────────────────────────────────────────────────
  const [sidebarOpen, setSidebarOpen] = useState(true); // desktop collapse (md+)
  const [mobileOpen, setMobileOpen] = useState(false);  // off-canvas drawer (< md)
  const [lastPath, setLastPath] = useState(location.pathname);
  const isDesktop = useIsDesktop();
  const drawerHidden = !isDesktop && !mobileOpen;
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);

  // Close the mobile drawer whenever the route changes.
  if (lastPath !== location.pathname) {
    setLastPath(location.pathname);
    setMobileOpen(false);
  }

  // While the drawer is open: move focus into it and close it on Escape.
  useEffect(() => {
    if (!mobileOpen) return;
    closeButtonRef.current?.focus();
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setMobileOpen(false);
        menuButtonRef.current?.focus();
      }
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, [mobileOpen]);
  const [userDropdownOpen, setUserDropdownOpen] = useState(false);
  const { user, logout: storeLogout } = useAuthStore();
  const userEmail = user?.email ?? '';
  const userRol = user?.rol ?? '';
  const isSuperAdmin = userRol === 'SuperAdmin';

  // Modo simple/avanzado — persistido en localStorage
  const [modoAvanzado, setModoAvanzado] = useState(
    () => localStorage.getItem('adminModoAvanzado') === 'true'
  );

  useEffect(() => {
    localStorage.setItem('adminModoAvanzado', String(modoAvanzado));
  }, [modoAvanzado]);

  const displayName = userEmail.split('@')[0] || 'Usuario';
  const rolColor = ROLE_COLORS[userRol] ?? ROLE_COLORS.Viewer;

  // Filtrar items del menú según modo
  const itemsVisibles = MENU_ITEMS.filter(item => {
    if (item.simple) return true;
    if (item.advanced && modoAvanzado) return true;
    return false;
  });

  // Filtrar por rol
  const itemsFiltrados = itemsVisibles.filter(item => {
    // Si el item define roles, el usuario debe tener uno de ellos
    if (item.roles && !item.roles.includes(userRol)) {
      return false;
    }
    // Usuarios y Auditoría solo para SuperAdmin
    if ((item.path === '/usuarios' || item.path === '/auditoria') && !isSuperAdmin) {
      return false;
    }
    return true;
  });

  // Labels are always shown in the mobile drawer; on md+ they follow the collapse state.
  const labelVisibility = sidebarOpen ? '' : 'md:hidden';

  // ── Logout ─────────────────────────────────────────────────
  const handleLogout = async () => {
    try { await api.auth.logout(); } catch (err) { console.warn('Logout failed:', err); }
    storeLogout();
    window.location.href = '/login';
  };

  // ── Render ─────────────────────────────────────────────────
  return (
    <div className="flex h-screen bg-slate-900">

      {/* ═══ SIDEBAR ════════════════════════════════════════════ */}
      {/* Backdrop for the mobile drawer */}
      {mobileOpen && (
        <div
          className="fixed inset-0 z-40 bg-black/60 md:hidden"
          aria-hidden="true"
          onClick={() => setMobileOpen(false)}
        />
      )}

      <aside
        id="admin-sidebar"
        aria-label="Menú principal"
        inert={drawerHidden}
        className={`fixed inset-y-0 left-0 z-50 w-60 md:static md:z-auto md:translate-x-0
          ${mobileOpen ? 'translate-x-0 shadow-2xl md:shadow-none' : '-translate-x-full'}
          ${sidebarOpen ? 'md:w-60' : 'md:w-16'} bg-slate-950 text-slate-100 transition-all duration-300 flex flex-col`}>

        {/* Header del sidebar */}
        <div className="p-4 flex items-center justify-between border-b border-slate-800">
          <div className={`flex items-center gap-2 ${labelVisibility}`}>
              <div className="w-8 h-8 bg-emerald-500 rounded-lg flex items-center justify-center">
                <span className="text-white font-black text-sm">DS</span>
              </div>
              <div>
                <h1 className="text-sm font-bold text-emerald-400 leading-tight">Descubre</h1>
                <p className="text-xs text-slate-500 leading-tight">Samaipata</p>
              </div>
          </div>
          <button onClick={() => setSidebarOpen(!sidebarOpen)}
            className={`hidden md:inline-flex p-2 hover:bg-slate-800 rounded-lg text-slate-400 hover:text-slate-100 transition-colors ${FOCUS_RING}`}
            title={sidebarOpen ? 'Colapsar' : 'Expandir'}
            aria-label={sidebarOpen ? 'Colapsar menú' : 'Expandir menú'}>
            <Menu size={18} />
          </button>
          <button ref={closeButtonRef} onClick={() => { setMobileOpen(false); menuButtonRef.current?.focus(); }}
            className={`md:hidden p-2 hover:bg-slate-800 rounded-lg text-slate-400 hover:text-slate-100 transition-colors ${FOCUS_RING}`}
            aria-label="Cerrar menú">
            <X size={18} />
          </button>
        </div>

        {/* Navegación */}
        <nav className="mt-3 flex-1 overflow-y-auto px-2 space-y-0.5">
          {itemsFiltrados.map(item => {
            const isActive = location.pathname === item.path || 
              (item.path !== '/' && location.pathname.startsWith(item.path));
            
            return (
              <Link key={item.path} to={item.path}
                onClick={() => setMobileOpen(false)}
                aria-current={isActive ? 'page' : undefined}
                className={`flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm transition-all group ${FOCUS_RING}
                  ${isActive 
                    ? 'bg-emerald-500/15 text-emerald-400 font-semibold' 
                    : 'text-slate-400 hover:bg-slate-800 hover:text-slate-200'
                  }`}>
                <item.icon size={18} className="flex-shrink-0" />
                <span className={`truncate ${labelVisibility}`}>{item.label}</span>
              </Link>
            );
          })}
        </nav>

        {/* Separador + Toggle Modo */}
        <div className="border-t border-slate-800 p-2">
          <button onClick={() => setModoAvanzado(!modoAvanzado)}
            className={`flex items-center gap-3 w-full px-3 py-2.5 rounded-xl text-sm transition-all ${FOCUS_RING}
              ${modoAvanzado 
                ? 'bg-slate-800 text-amber-400' 
                : 'text-slate-500 hover:bg-slate-800 hover:text-slate-300'
              }`}
            title={modoAvanzado ? 'Cambiar a modo simple' : 'Activar modo avanzado'}>
            {modoAvanzado ? <EyeOff size={18} /> : <Eye size={18} />}
            <span className={`truncate ${labelVisibility}`}>{modoAvanzado ? 'Modo Simple' : 'Modo Avanzado'}</span>
            <ChevronRight size={14} className={`ml-auto transition-transform ${modoAvanzado ? 'rotate-90' : ''} ${labelVisibility}`} />
          </button>
        </div>

        {/* Logout */}
        <div className="border-t border-slate-800 p-2">
          <button onClick={handleLogout}
            className={`flex items-center gap-3 w-full px-3 py-2.5 rounded-xl text-sm text-red-400/70 
              hover:bg-red-500/10 hover:text-red-400 transition-all ${FOCUS_RING}`}>
            <LogOut size={18} />
            <span className={labelVisibility}>Salir</span>
          </button>
        </div>
      </aside>

      {/* ═══ CONTENIDO PRINCIPAL ═══════════════════════════════ */}
      <div className="flex-1 min-w-0 flex flex-col overflow-hidden">

        {/* Header superior */}
        <header className="h-14 bg-slate-950/50 border-b border-slate-800 flex items-center justify-between gap-2 px-4 md:px-6 flex-shrink-0">
          <div className="flex items-center gap-2 min-w-0">
            <button ref={menuButtonRef} onClick={() => setMobileOpen(true)}
              className={`md:hidden p-2 -ml-2 hover:bg-slate-800 rounded-lg text-slate-300 hover:text-slate-100 transition-colors ${FOCUS_RING}`}
              aria-label="Abrir menú"
              aria-controls="admin-sidebar"
              aria-expanded={mobileOpen}>
              <Menu size={20} />
            </button>
            <span className="text-xs text-slate-600 truncate">
              Panel de Turismo — {modoAvanzado ? 'Avanzado' : 'Simple'}
            </span>
          </div>

          {/* Usuario */}
          <div className="relative">
            <button onClick={() => setUserDropdownOpen(!userDropdownOpen)}
              aria-expanded={userDropdownOpen}
              aria-haspopup="menu"
              className={`flex items-center gap-2.5 px-2 py-1.5 rounded-xl hover:bg-slate-800 transition-colors ${FOCUS_RING}`}>
              <div className="w-7 h-7 bg-emerald-500/20 rounded-full flex items-center justify-center">
                <User size={14} className="text-emerald-400" />
              </div>
              <div className="text-left hidden sm:block">
                <p className="text-xs font-semibold text-slate-300 capitalize leading-tight">{displayName}</p>
                <p className={`text-[10px] font-medium px-1.5 py-0.5 rounded-full border inline-block ${rolColor}`}>
                  {userRol}
                </p>
              </div>
              <ChevronDown size={14} className={`text-slate-500 transition-transform ${userDropdownOpen ? 'rotate-180' : ''}`} />
            </button>

            {userDropdownOpen && (
              <>
                <div className="fixed inset-0 z-40" onClick={() => setUserDropdownOpen(false)} />
                <div className="absolute right-0 top-full mt-2 w-52 bg-slate-800 border border-slate-700 rounded-xl shadow-2xl z-50 overflow-hidden py-2">
                  <div className="px-4 py-2.5 border-b border-slate-700">
                    <p className="text-[10px] text-slate-500 uppercase tracking-wider font-semibold">Sesión activa</p>
                    <p className="text-sm text-slate-200 font-medium truncate mt-0.5">{userEmail}</p>
                    <span className={`text-xs font-medium px-2 py-0.5 rounded-full border inline-block mt-1 ${rolColor}`}>
                      {userRol}
                    </span>
                  </div>
                  <button onClick={handleLogout}
                    className="flex items-center gap-2 w-full px-4 py-2.5 text-red-400 hover:bg-red-500/10 transition-colors text-sm">
                    <LogOut size={16} />
                    Cerrar Sesión
                  </button>
                </div>
              </>
            )}
          </div>
        </header>

        {/* Contenido de la página */}
        <main className="flex-1 overflow-y-auto p-4 md:p-6 bg-slate-900">
          <ErrorBoundary>
            <AnimatePresence mode="wait">
              <motion.div
                key={location.pathname}
                initial={{ opacity: 0, y: 8 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, y: -8 }}
                transition={{ duration: 0.2 }}
              >
                {children}
              </motion.div>
            </AnimatePresence>
          </ErrorBoundary>
        </main>
      </div>
    </div>
  );
}
