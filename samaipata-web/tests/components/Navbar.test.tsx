import { render, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { Navbar } from '@/components/shared/Navbar';
import en from '@/messages/en.json';
import es from '@/messages/es.json';

vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn(), prefetch: vi.fn() }),
  usePathname: () => '/es',
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
}));

// The command palette fetches from the API; it is irrelevant to the logo link.
vi.mock('@/components/shared/CommandMenu', () => ({ CommandMenu: () => null }));

function renderNavbar(locale: 'es' | 'en', messages: Record<string, unknown>) {
  return render(
    <NextIntlClientProvider locale={locale} messages={messages}>
      <Navbar />
    </NextIntlClientProvider>
  );
}

describe('Navbar logo', () => {
  it('has an accessible name and points to the localized home', () => {
    renderNavbar('es', es);

    expect(screen.getByRole('link', { name: es.Navbar.logoLabel })).toHaveAttribute('href', '/es');
  });

  it('translates the accessible name', () => {
    renderNavbar('en', en);

    expect(screen.getByRole('link', { name: en.Navbar.logoLabel })).toHaveAttribute('href', '/en');
  });
});
