import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuthStore } from '../lib/api/useAuthStore';

const SESSION_KEYS = ['userEmail'];

interface ProtectedRouteProps {
  requiredRoles?: string[];
}

function hasValidSession(): boolean {
  const zustandAuth = useAuthStore.getState().isAuthenticated;
  if (zustandAuth) return true;
  return SESSION_KEYS.every(key => !!localStorage.getItem(key));
}

function clearSession() {
  SESSION_KEYS.forEach(key => localStorage.removeItem(key));
}

function isOnLoginPage(): boolean {
  return window.location.pathname === '/login';
}

export function ProtectedRoute({ requiredRoles }: ProtectedRouteProps) {
  const location = useLocation();
  const user = useAuthStore.getState().user;

  if (!hasValidSession()) {
    if (!isOnLoginPage()) {
      clearSession();
    }
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (requiredRoles && user && !requiredRoles.includes(user.rol)) {
    return <Navigate to="/403" replace />;
  }

  return <Outlet />;
}
