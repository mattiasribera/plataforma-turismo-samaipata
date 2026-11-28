import type { MetadataRoute } from 'next';

export default function robots(): MetadataRoute.Robots {
  try {
    const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';
    
    return {
      rules: {
        userAgent: '*',
        allow: '/',
        disallow: '/admin/',
      },
      sitemap: `${siteUrl}/sitemap.xml`,
    };
  } catch {
    // Fallback: ensure crawlers can always index the site
    return {
      rules: {
        userAgent: '*',
        allow: '/',
        disallow: '/admin/',
      },
      sitemap: 'https://samaipata-demo.vercel.app/sitemap.xml',
    };
  }
}
