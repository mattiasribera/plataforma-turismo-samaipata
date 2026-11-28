'use client';

import { Link } from '@/src/i18n/navigation';
import { MapPin, Clock, Facebook, Instagram, Youtube, ExternalLink } from 'lucide-react';

const emergencyNumbers = [
  { name: 'SAMU', number: '168', icon: '🚑' },
  { name: 'Policía', number: '110', icon: '🚔' },
  { name: 'Bomberos', number: '119', icon: '🚒' },
  { name: 'Defensa Civil', number: '104', icon: '🛡️' },
];

export function Footer() {
  // Paths are locale-agnostic: the next-intl Link adds the active locale prefix.
  const navLinks = [
    { label: 'Atractivos Turísticos', href: '/atractivos' },
    { label: 'Servicios', href: '/servicios' },
    { label: 'Mapa Interactivo', href: '/mapa' },
    { label: 'Estado de la Carretera', href: '/mapa?mode=carretera' },
    { label: 'Mi Viaje', href: '/mi-viaje' },
  ];

  const infoLinks = [
    { label: 'Cómo Llegar', href: '/mapa?mode=carretera' },
    { label: 'Noticias y Prensa', href: '/noticias' },
  ];

  return (
    <footer className="bg-black text-stone-300">
      {/* Emergency Banner */}
      <div className="bg-gradient-to-r from-red-950/50 via-red-900/30 to-red-950/50 border-b border-red-900/30">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4">
          <div className="flex flex-col sm:flex-row items-center justify-between gap-4">
            <div className="flex items-center gap-3">
              <div className="relative">
                <div className="w-3 h-3 rounded-full bg-red-500 animate-pulse" />
                <div className="absolute inset-0 w-3 h-3 rounded-full bg-red-500 animate-ping" />
              </div>
              <span className="text-sm font-bold text-red-400 uppercase tracking-wider">
                Líneas de Emergencia
              </span>
            </div>
            <div className="flex flex-wrap justify-center sm:justify-end gap-4 sm:gap-6">
              {emergencyNumbers.map((item) => (
                <a
                  key={item.name}
                  href={`tel:${item.number}`}
                  className="flex items-center gap-2 text-sm hover:text-red-400 transition-colors group"
                >
                  <span className="text-base">{item.icon}</span>
                  <span className="font-semibold">{item.name}:</span>
                  <span className="font-mono text-red-400 group-hover:underline">{item.number}</span>
                </a>
              ))}
            </div>
          </div>
        </div>
      </div>

      {/* Main Footer Content */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12 md:py-16">
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-10 lg:gap-12">
          
          {/* Brand Column */}
          <div className="lg:col-span-1">
            <Link href="/" className="inline-block">
              <h2 className="text-2xl font-black text-white tracking-tight">
                SAMAIPATA<span className="text-emerald-500">.</span>
              </h2>
            </Link>
            <p className="mt-4 text-sm text-stone-500 leading-relaxed">
              Patrimonio de la Humanidad. La capital del descanso de Bolivia.
              Descubre la magia de nuestros valles y la calidez de nuestra gente.
            </p>
            <div className="flex gap-3 mt-6">
              <a
                href="https://facebook.com/samaipata"
                target="_blank"
                rel="noopener noreferrer"
                className="p-2 rounded-lg bg-stone-900 hover:bg-emerald-900/30 text-stone-400 hover:text-emerald-400 transition-colors"
                aria-label="Facebook"
              >
                <Facebook className="w-5 h-5" />
              </a>
              <a
                href="https://instagram.com/samaipata"
                target="_blank"
                rel="noopener noreferrer"
                className="p-2 rounded-lg bg-stone-900 hover:bg-emerald-900/30 text-stone-400 hover:text-emerald-400 transition-colors"
                aria-label="Instagram"
              >
                <Instagram className="w-5 h-5" />
              </a>
              <a
                href="https://youtube.com/samaipata"
                target="_blank"
                rel="noopener noreferrer"
                className="p-2 rounded-lg bg-stone-900 hover:bg-emerald-900/30 text-stone-400 hover:text-emerald-400 transition-colors"
                aria-label="YouTube"
              >
                <Youtube className="w-5 h-5" />
              </a>
            </div>
          </div>

          {/* Quick Links */}
          <div>
            <h3 className="text-sm font-black uppercase tracking-widest text-white mb-4">
              Explorar
            </h3>
            <ul className="space-y-3">
              {navLinks.map((item) => (
                <li key={item.href}>
                  <Link
                    href={item.href}
                    className="text-sm text-stone-400 hover:text-emerald-400 transition-colors flex items-center gap-2 group"
                  >
                    <span className="w-1 h-1 rounded-full bg-stone-700 group-hover:bg-emerald-500 transition-colors" />
                    {item.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          {/* Contact */}
          <div>
            <h3 className="text-sm font-black uppercase tracking-widest text-white mb-4">
              Contacto
            </h3>
            <ul className="space-y-4">
              <li className="flex items-start gap-3">
                <MapPin className="w-5 h-5 text-emerald-500 shrink-0 mt-0.5" />
                <div>
                  <p className="text-sm text-stone-400">
                    Plaza Principal s/n<br />
                    Samaipata, Santa Cruz
                  </p>
                </div>
              </li>
              <li className="flex items-start gap-3">
                <Clock className="w-5 h-5 text-emerald-500 shrink-0 mt-0.5" />
                <div>
                  <p className="text-sm text-stone-400">
                    Lun - Vie: 8:00 - 18:00<br />
                    Sáb: 9:00 - 13:00
                  </p>
                </div>
              </li>
            </ul>
          </div>

          {/* Useful Links */}
          <div>
            <h3 className="text-sm font-black uppercase tracking-widest text-white mb-4">
              Información
            </h3>
            <ul className="space-y-3">
              {infoLinks.map((item) => (
                <li key={item.label}>
                  <Link
                    href={item.href}
                    className="text-sm text-stone-400 hover:text-emerald-400 transition-colors flex items-center gap-2 group"
                  >
                    <ExternalLink className="w-3 h-3 opacity-50 group-hover:opacity-100 transition-opacity" />
                    {item.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        </div>
      </div>

      {/* Bottom Bar */}
      <div className="border-t border-stone-900">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6">
          <div className="flex flex-col sm:flex-row items-center justify-between gap-4">
            <p className="text-xs text-stone-500">
              © {new Date().getFullYear()} Samaipata Turismo. Proyecto independiente, sin afiliación con la Alcaldía Municipal de Samaipata.
            </p>
          </div>
        </div>
      </div>
    </footer>
  );
}