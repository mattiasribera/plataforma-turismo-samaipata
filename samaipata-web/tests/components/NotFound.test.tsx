import { render, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import NotFound from '@/app/[locale]/not-found';
import en from '@/messages/en.json';
import es from '@/messages/es.json';
import pt from '@/messages/pt.json';

// The real locale-aware Link (next-intl, inlined in vitest.config.ts) is used here.
// createNavigation also binds next/navigation's redirect helpers at import time,
// which the shared mock in tests/setup.tsx does not provide.
vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn(), prefetch: vi.fn() }),
  usePathname: () => '/',
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
}));

function renderWithLocale(locale: 'es' | 'en' | 'pt', messages: Record<string, unknown>) {
  return render(
    <NextIntlClientProvider locale={locale} messages={messages}>
      <NotFound />
    </NextIntlClientProvider>
  );
}

describe('NotFound page', () => {
  it('renders translated copy for English', () => {
    renderWithLocale('en', en);

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(en.NotFound.title);
    expect(screen.getByText(en.NotFound.description)).toBeInTheDocument();
  });

  it('keeps the active locale in every link', () => {
    renderWithLocale('en', en);

    expect(screen.getByRole('link', { name: en.NotFound.home })).toHaveAttribute('href', '/en');
    expect(screen.getByRole('link', { name: en.NotFound.atractivos })).toHaveAttribute('href', '/en/atractivos');
    expect(screen.getByRole('link', { name: en.NotFound.mapa })).toHaveAttribute('href', '/en/mapa');
  });

  it('renders Spanish and Portuguese copy from their catalogs', () => {
    const { unmount } = renderWithLocale('es', es);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(es.NotFound.title);
    expect(screen.getByRole('link', { name: es.NotFound.home })).toHaveAttribute('href', '/es');
    unmount();

    renderWithLocale('pt', pt);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(pt.NotFound.title);
    expect(screen.getByRole('link', { name: pt.NotFound.mapa })).toHaveAttribute('href', '/pt/mapa');
  });

  it('defines the same NotFound keys in every catalog', () => {
    const keys = Object.keys(es.NotFound).sort();
    expect(Object.keys(en.NotFound).sort()).toEqual(keys);
    expect(Object.keys(pt.NotFound).sort()).toEqual(keys);
  });
});
