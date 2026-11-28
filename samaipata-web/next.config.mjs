import withSerwistInit from "@serwist/next";
import createNextIntlPlugin from 'next-intl/plugin';

const withBundleAnalyzer = process.env.ANALYZE === 'true'
  ? (await import('@next/bundle-analyzer')).default({ enabled: true })
  : (config) => config;

const withNextIntlPlugin = createNextIntlPlugin('./src/i18n/request.tsx');

const withSerwist = withSerwistInit({
  swSrc: "app/sw.ts",
  swDest: "public/sw.js",
  // A dev service worker serves stale chunks across HMR reloads; production
  // builds still emit public/sw.js.
  disable: process.env.NODE_ENV === "development",
});

const nextConfig = {
  output: 'standalone',
  eslint: { ignoreDuringBuilds: false },
  typescript: { ignoreBuildErrors: true },
  compiler: {
    removeConsole: process.env.NODE_ENV === "production" ? { exclude: ["error"] } : false,
  },
  experimental: {
  },
  async redirects() {
    return [
      // Deleted category pages → redirect to /servicios with category filter
      {
        source: '/:locale/hoteles',
        destination: '/:locale/servicios?categoria=hospedaje',
        permanent: true,
      },
      {
        source: '/:locale/restaurantes',
        destination: '/:locale/servicios?categoria=gastronomia',
        permanent: true,
      },
      {
        source: '/:locale/guias',
        destination: '/:locale/servicios?categoria=turismo-guias',
        permanent: true,
      },
      {
        source: '/:locale/transporte',
        destination: '/:locale/servicios?categoria=transporte',
        permanent: true,
      },
    ];
  },
  webpack: (config, { dev }) => {
    config.ignoreWarnings = [
      ...(config.ignoreWarnings || []),
      /node_modules\\next-intl/,
    ];
    if (dev) {
      // Fix: chunks grandes con sourcemaps inline base64 se truncan en Docker
      // (SyntaxError: Invalid or unexpected token en layout.js). 'eval' los elimina.
      config.devtool = 'eval';
      config.watchOptions = {
        ignored: ['**/.next/**', '**/node_modules/**', '**/public/config/**', '**/public/sw.js']
      };
    }
    return config;
  },
  async rewrites() {
    const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || 'http://127.0.0.1:8080/api';
    // Keep the API's own protocol and port: an https host without a port (e.g. a hosted demo API)
    // must not be rewritten to http://host:8080.
    let origin = 'http://127.0.0.1:8080';
    try {
      origin = new URL(apiUrl).origin;
    } catch { /* use fallback */ }
    return [
      {
        source: '/api/:path*',
        destination: `${origin}/api/:path*`
      },
      {
        source: '/hubs/:path*',
        destination: `${origin}/hubs/:path*`
      }
    ]
  },
  images: {
    remotePatterns: [
      { protocol: 'https', hostname: 'images.unsplash.com' },
      { protocol: 'https', hostname: '**.unsplash.com' },
      { protocol: 'https', hostname: 'placehold.co' },
      { protocol: 'https', hostname: 'picsum.photos' },
      { protocol: 'https', hostname: 'res.cloudinary.com' },
      { protocol: 'https', hostname: '**.res.cloudinary.com' },
      { protocol: 'http', hostname: '127.0.0.1' },
      { protocol: 'http', hostname: 'localhost' },
      ...(() => {
        const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://127.0.0.1:8080/api';
        try {
          const hostname = new URL(apiUrl).hostname;
          return [{ protocol: 'http', hostname }];
        } catch {
          return [];
        }
      })(),
    ],
    formats: ['image/avif', 'image/webp'],
    deviceSizes: [640, 750, 828, 1080, 1200, 1920, 2048],
    imageSizes: [16, 32, 48, 64, 96, 128, 256, 384],
  },
};
export default withBundleAnalyzer(withNextIntlPlugin(withSerwist(nextConfig)));
