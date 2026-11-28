'use client';

import Script from 'next/script';
import { useEffect, useState } from 'react';
import type { PortalConfig } from '@/lib/fetch-config';

export function AnalyticsScripts({ config }: { config: PortalConfig | null }) {
  const [gaId, setGaId] = useState<string | null>(null);
  const [pixelId, setPixelId] = useState<string | null>(null);

  useEffect(() => {
    if (config) {
      if (config.googleAnalyticsId) setGaId(config.googleAnalyticsId);
      if (config.metaPixelId) setPixelId(config.metaPixelId);
    }
  }, [config]);

  return (
    <>
      {/* Google Analytics */}
      {gaId && (
        <>
          <Script
            src={`https://www.googletagmanager.com/gtag/js?id=${gaId}`}
            strategy="afterInteractive"
          />
          <Script id="ga-config" strategy="afterInteractive">
            {`
              window.dataLayer = window.dataLayer || [];
              function gtag(){dataLayer.push(arguments);}
              gtag('js', new Date());
              gtag('config', '${gaId}');
            `}
          </Script>
        </>
      )}

      {/* Meta Pixel */}
      {pixelId && (
        <Script id="meta-pixel" strategy="afterInteractive">
          {`
            !function(f,b,e,v,n,t,s)
            {if(f.fbq)return;n=f.fbq=function(){n.callMethod?
            n.callMethod.apply(n,arguments):n.queue.push(arguments)};
            if(!f._fbq)f._fbq=n;n.push=n;n.loaded=!0;n.version='2.0';
            n.queue=[];t=b.createElement(e);t.async=!0;
            t.src=v;s=b.getElementsByTagName(e)[0];
            s.parentNode.insertBefore(t,s)}(window, document,'script',
            'https://connect.facebook.net/en_US/fbevents.js');
            fbq('init', '${pixelId}');
            fbq('track', 'PageView');
          `}
        </Script>
      )}
    </>
  );
}

export function SeoMeta({ config }: { config: PortalConfig | null }) {
  if (!config) return null;

  const customTitle = config.seoTitulo;
  const customDesc = config.seoDescripcion;

  if (!customTitle && !customDesc) return null;

  return (
    <>
      {customTitle && (
        <title>{customTitle}</title>
      )}
      {customDesc && (
        <>
          <meta name="description" content={customDesc} />
          <meta property="og:description" content={customDesc} />
        </>
      )}
    </>
  );
}