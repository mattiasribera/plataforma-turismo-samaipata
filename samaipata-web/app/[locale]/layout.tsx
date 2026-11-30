import type { Metadata } from 'next';
import { Inter, Outfit } from 'next/font/google';
import { NextIntlClientProvider } from 'next-intl';
import { getMessages } from 'next-intl/server';
import { notFound } from 'next/navigation';
import { locales, type Locale } from '../../src/i18n/routing';
import '../globals.css';
import { QueryProvider } from '@/components/providers/query-provider';
import { Navbar } from '@/components/shared/Navbar';
import { BottomNav } from '@/components/shared/BottomNav';
import { MotionProvider } from '@/components/providers/motion-provider';
import { OfflineProvider } from '@/components/providers/OfflineProvider';
import { ThemeProvider } from '@/components/providers/ThemeProvider';
import { ContactoPopup } from '@/components/shared/ContactoPopup';
import { AlertBanner } from '@/components/shared/AlertBanner';
import { EmergencyFab } from '@/components/shared/EmergencyFab';
import { ReconnectionToast } from '@/components/shared/ReconnectionToast';
import { DemoWakePing } from '@/components/shared/DemoWakePing';
import { Footer } from '@/components/shared/Footer';
import { AnalyticsScripts, SeoMeta } from '@/components/shared/AnalyticsScripts';
import { getPortalConfig } from '@/lib/fetch-config';

const inter = Inter({ subsets: ['latin'], variable: '--font-inter', display: 'swap' });
const outfit = Outfit({ subsets: ['latin'], variable: '--font-outfit', display: 'swap' });


export const metadata: Metadata = {
  metadataBase: new URL(process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app'),
  title: {
    template: '%s | Samaipata Turismo',
    default: 'Samaipata Turismo | La magia del oriente boliviano',
  },
  description: 'Descubre la capital del descanso de Bolivia. Patrimonio de la Humanidad, naturaleza virgen y hospitalidad valluna.',
  manifest: '/manifest.json',
  other: {
    'mobile-web-app-capable': 'yes',
  },
  appleWebApp: {
    capable: true,
    statusBarStyle: 'default',
    title: 'Samaipata',
  },
  formatDetection: {
    telephone: false,
  },
icons: {
    icon: '/favicon.svg',
    apple: '/apple-touch-icon.png',
  },
} satisfies Metadata;

export const viewport = {
  themeColor: [
    { media: '(prefers-color-scheme: light)', color: '#10b981' },
    { media: '(prefers-color-scheme: dark)', color: '#064e3b' },
  ],
  width: 'device-width',
  initialScale: 1,
  maximumScale: 5,
  viewportFit: 'cover',
};

export default async function LocaleLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ locale: string }>;
}) {
  const { locale } = await params;

  if (!locales.includes(locale as Locale)) {
    notFound();
  }

  const messages = await getMessages();
  const portalConfig = await getPortalConfig();

  return (
    <html lang={locale} suppressHydrationWarning>
      <head>
        <SeoMeta config={portalConfig} />
        <link rel="preconnect" href="https://fonts.googleapis.com" />
        <link rel="preconnect" href="https://fonts.gstatic.com" crossOrigin="anonymous" />
        {/* eslint-disable-next-line @next/next/no-page-custom-font */}
        <link
          href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&display=swap"
          rel="stylesheet"
        />
      </head>
      <body className={`${inter.variable} ${outfit.variable} font-sans antialiased bg-stone-50 dark:bg-black text-stone-900 dark:text-stone-100 relative overflow-x-hidden`}>
        <script
          dangerouslySetInnerHTML={{
            __html: `window.addEventListener('unhandledrejection', function(e) { if (process.env.NODE_ENV === 'development') console.warn('[Unhandled]', e.reason); });`
          }}
        />
        <DemoWakePing />
        <AnalyticsScripts config={portalConfig} />
        <EmergencyFab />
        <a
          href="#main-content"
          className="sr-only focus:not-sr-only focus:absolute focus:p-4 focus:bg-white dark:focus:bg-stone-900 focus:text-stone-900 dark:focus:text-stone-100 focus:z-50 focus:top-0 focus:left-0 focus:rounded-br-xl focus:shadow-lg focus:ring-2 focus:ring-emerald-500 font-bold"
        >
          Saltar al contenido principal
        </a>
        <ThemeProvider attribute="class" defaultTheme="system" enableSystem>
          <NextIntlClientProvider messages={messages}>
            <OfflineProvider>
              <QueryProvider>
                <MotionProvider>
                  <Navbar />
                  <main id="main-content" className="relative z-10 pb-24 md:pb-0">
                    {children}
                  </main>
                  <BottomNav />
                  <Footer />
                  <ContactoPopup />
                  <AlertBanner />
                  <ReconnectionToast />
                </MotionProvider>
              </QueryProvider>
            </OfflineProvider>
          </NextIntlClientProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}
