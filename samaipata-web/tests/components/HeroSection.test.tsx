import { fireEvent, render, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { HeroSection } from '@/components/shared/HeroSection';

// HeroSection uses the real locale-aware Link from next-intl; createNavigation binds
// next/navigation's redirect helpers at import time, missing from the shared mock.
vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn(), prefetch: vi.fn() }),
  usePathname: () => '/',
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
}));

const MAIN_ALT = 'Paisaje de Samaipata — valles andinos';
const SECONDARY_ALT = 'Cascada cristalina en Samaipata';
const TITLE_ALT = 'El Fuerte de Samaipata — piedra tallada precolombina';

function renderHero(props: React.ComponentProps<typeof HeroSection> = {}, locale = 'es') {
  return render(
    <NextIntlClientProvider locale={locale} messages={{}}>
      <HeroSection {...props} />
    </NextIntlClientProvider>
  );
}

describe('HeroSection', () => {
  it('uses local images when no hero URLs are configured', () => {
    renderHero();
    expect(screen.getByAltText(MAIN_ALT)).toHaveAttribute('src', '/images/hero-atractivos.jpg');
    expect(screen.getByAltText(SECONDARY_ALT)).toHaveAttribute('src', '/images/hero-servicios.jpg');
    expect(screen.getByAltText(TITLE_ALT)).toHaveAttribute('src', '/images/hero-samaipata.jpg');
  });

  it('swaps to the local fallback when the configured image fails to load', () => {
    renderHero({ heroImage1: 'https://cdn.example.com/missing.jpg' });
    const img = screen.getByAltText(MAIN_ALT);
    expect(img).toHaveAttribute('src', 'https://cdn.example.com/missing.jpg');

    fireEvent.error(img);

    expect(screen.getByAltText(MAIN_ALT)).toHaveAttribute('src', '/images/hero-atractivos.jpg');
  });

  it('hides the image when the fallback also fails', () => {
    renderHero({ heroImage1: 'https://cdn.example.com/missing.jpg' });
    fireEvent.error(screen.getByAltText(MAIN_ALT));
    fireEvent.error(screen.getByAltText(MAIN_ALT));

    expect(screen.queryByAltText(MAIN_ALT)).not.toBeInTheDocument();
  });

  it('falls back when the image already failed before hydration', () => {
    const proto = HTMLImageElement.prototype;
    const complete = vi.spyOn(proto, 'complete', 'get').mockReturnValue(true);
    const naturalWidth = vi.spyOn(proto, 'naturalWidth', 'get').mockReturnValue(0);
    try {
      renderHero({ heroImage1: 'https://cdn.example.com/missing.jpg' });
      expect(screen.getByAltText(MAIN_ALT)).toHaveAttribute('src', '/images/hero-atractivos.jpg');
    } finally {
      complete.mockRestore();
      naturalWidth.mockRestore();
    }
  });

  it('does not repeat the same configured image in every slot', () => {
    const url = 'https://cdn.example.com/hero.jpg';
    renderHero({ heroImage1: url, heroImage2: url, heroImage3: url });
    expect(screen.getByAltText(MAIN_ALT)).toHaveAttribute('src', url);
    expect(screen.getByAltText(SECONDARY_ALT)).toHaveAttribute('src', '/images/hero-servicios.jpg');
    expect(screen.getByAltText(TITLE_ALT)).toHaveAttribute('src', '/images/hero-samaipata.jpg');
  });

  it('prefixes the hero navigation links with the active locale', () => {
    renderHero({}, 'en');

    expect(screen.getByRole('link', { name: /Atractivos/ })).toHaveAttribute('href', '/en/atractivos');
    expect(screen.getByRole('link', { name: /Servicios/ })).toHaveAttribute('href', '/en/servicios');
    expect(screen.getByRole('link', { name: /Mapa/ })).toHaveAttribute('href', '/en/mapa');
  });
});
