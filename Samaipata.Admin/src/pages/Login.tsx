import React, { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { isAxiosError } from 'axios';
import { Lock, User, LogIn, AlertCircle, Info, Loader2 } from 'lucide-react';
import { authService } from '../services/authService';
import { useDemoWake } from '../hooks/useDemoWake';

function getLoginErrorMessage(err: unknown): string {
  if (isAxiosError(err)) {
    if (!err.response) {
      return 'No se pudo conectar con el servidor. Verifique su conexión e intente nuevamente.';
    }
    if (err.response.status === 401) {
      return 'Correo o contraseña incorrectos.';
    }
    if (err.response.status === 429) {
      return 'Demasiados intentos. Intente nuevamente en un minuto.';
    }
  }
  return 'No se pudo iniciar sesión. Intente nuevamente.';
}

export function Login() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const sessionExpired = searchParams.get('expired') === '1';
  const { waking, secondsLeft } = useDemoWake();

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');

    try {
      // authService.login stores the user in the auth store on success.
      await authService.login({ email, password });
      navigate('/', { replace: true });
    } catch (err) {
      setPassword('');
      setError(getLoginErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#0f172a] relative overflow-hidden">
      {/* Background decoration */}
      <div className="absolute top-0 left-0 w-full h-full">
        <div className="absolute top-[-10%] left-[-10%] w-[40%] h-[40%] bg-emerald-500/10 rounded-full blur-[120px]"></div>
        <div className="absolute bottom-[-10%] right-[-10%] w-[40%] h-[40%] bg-blue-500/10 rounded-full blur-[120px]"></div>
      </div>

      <div className="w-full max-w-md p-8 relative z-10">
        <div className="bg-white/5 backdrop-blur-xl border border-white/10 rounded-3xl p-8 shadow-2xl">
          <div className="text-center mb-8">
            <div className="inline-flex items-center justify-center w-16 h-16 bg-emerald-500 rounded-2xl mb-4 shadow-lg shadow-emerald-500/20">
              <Lock className="text-white w-8 h-8" />
            </div>
            <h1 className="text-3xl font-bold text-white mb-2">Samaipata Admin</h1>
            <p className="text-slate-400">Inicia sesión para gestionar el portal</p>
          </div>

          {sessionExpired && !error && (
            <div
              role="status"
              className="mb-6 p-4 bg-blue-500/10 border border-blue-500/20 rounded-2xl flex items-center gap-3 text-blue-100 text-sm"
            >
              <Info className="w-5 h-5 flex-shrink-0 text-blue-400" aria-hidden="true" />
              Su sesión expiró. Vuelva a iniciar sesión.
            </div>
          )}

          {waking && (
            <div
              role="status"
              aria-live="polite"
              className="mb-6 p-4 bg-amber-500/10 border border-amber-500/20 rounded-2xl flex items-start gap-3 text-amber-100 text-sm"
            >
              <Loader2 className="w-5 h-5 flex-shrink-0 text-amber-400 animate-spin" aria-hidden="true" />
              <div>
                <p className="font-semibold">Despertando la demo…</p>
                <p>El servidor gratuito se apaga cuando nadie lo usa y tarda hasta un minuto en arrancar.</p>
                <p className="mt-1 text-amber-200/80">
                  {secondsLeft > 0 ? `Tiempo estimado: ${secondsLeft} s` : 'Ya casi está…'}
                </p>
              </div>
            </div>
          )}

          {error && (
            <div
              id="login-error"
              role="alert"
              className="mb-6 p-4 bg-red-500/10 border border-red-500/20 rounded-2xl flex items-center gap-3 text-red-100 text-sm"
            >
              <AlertCircle className="w-5 h-5 flex-shrink-0 text-red-400" aria-hidden="true" />
              {error}
            </div>
          )}

          <form onSubmit={handleLogin} className="space-y-6">
            <div>
              <label htmlFor="login-email" className="block text-sm font-medium text-slate-300 mb-2 ml-1">Correo Electrónico</label>
              <div className="relative">
                <User className="absolute left-4 top-1/2 -translate-y-1/2 w-5 h-5 text-slate-500" />
                <input
                  id="login-email"
                  type="email"
                  autoComplete="email"
                  required
                  aria-invalid={error ? true : undefined}
                  aria-describedby={error ? 'login-error' : undefined}
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  className="w-full bg-white/5 border border-white/10 rounded-2xl py-3 pl-12 pr-4 text-white focus:outline-none focus:ring-2 focus:ring-emerald-500/50 transition-all"
                  placeholder="admin@samaipata.travel"
                />
              </div>
            </div>

            <div>
              <label htmlFor="login-password" className="block text-sm font-medium text-slate-300 mb-2 ml-1">Contraseña</label>
              <div className="relative">
                <Lock className="absolute left-4 top-1/2 -translate-y-1/2 w-5 h-5 text-slate-500" />
                <input
                  id="login-password"
                  type="password"
                  autoComplete="current-password"
                  required
                  aria-invalid={error ? true : undefined}
                  aria-describedby={error ? 'login-error' : undefined}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  className="w-full bg-white/5 border border-white/10 rounded-2xl py-3 pl-12 pr-4 text-white focus:outline-none focus:ring-2 focus:ring-emerald-500/50 transition-all"
                  placeholder="••••••••"
                />
              </div>
            </div>

            <button
              type="submit"
              disabled={loading || waking}
              className="w-full bg-emerald-500 hover:bg-emerald-600 disabled:bg-emerald-500/50 text-white font-semibold py-4 rounded-2xl shadow-lg shadow-emerald-500/20 transition-all transform active:scale-[0.98] flex items-center justify-center gap-2"
            >
              {loading ? (
                <div className="w-5 h-5 border-2 border-white/30 border-t-white rounded-full animate-spin"></div>
              ) : (
                <>
                  <LogIn className="w-5 h-5" />
                  Entrar al Sistema
                </>
              )}
            </button>
          </form>

          <div className="mt-8 text-center">
            <p className="text-slate-500 text-xs">
              &copy; 2026 Samaipata Turismo. Todos los derechos reservados.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
