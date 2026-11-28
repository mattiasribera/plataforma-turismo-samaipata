import { ShieldAlert } from 'lucide-react';
import { Link } from 'react-router-dom';

export function NoPermission() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-900">
      <div className="max-w-md w-full text-center p-8">
        <div className="flex justify-center mb-6">
          <div className="p-4 bg-red-500/20 rounded-full">
            <ShieldAlert className="w-12 h-12 text-red-400" />
          </div>
        </div>
        <h1 className="text-3xl font-bold text-white mb-3">Acceso Denegado</h1>
        <p className="text-slate-400 mb-6">
          No tienes permisos suficientes para acceder a esta página.
          Si crees que esto es un error, contacta al administrador.
        </p>
        <Link
          to="/"
          className="inline-flex items-center gap-2 px-6 py-3 bg-emerald-600 hover:bg-emerald-700 text-white rounded-xl transition-colors font-medium"
        >
          Volver al Inicio
        </Link>
      </div>
    </div>
  );
}
