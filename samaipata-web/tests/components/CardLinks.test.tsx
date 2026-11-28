import { render, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { AtractivoCard } from '@/components/shared/AtractivoCard';
import { ServicioCard } from '@/components/shared/ServicioCard';
import AtractivosGrid from '@/components/catalog/AtractivosGrid';
import { AtractivoTuristico, ServicioTuristico, NivelPilar } from '@/types';
import es from '@/messages/es.json';

// The real locale-aware Link (next-intl) is used; createNavigation binds the
// redirect helpers at import time, which the shared mock does not provide.
vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn(), prefetch: vi.fn() }),
  usePathname: () => '/',
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
}));

const atractivo = {
  id: 'a1',
  nombre: 'El Fuerte',
  slug: 'el-fuerte',
  descripcion: 'Sitio arqueológico.',
  imagenUrl: 'https://example.com/fuerte.jpg',
  galeria: [],
  esDestacado: false,
  pilarSostenibilidad: NivelPilar.Cultural,
  categoria: { id: 'c1', nombre: 'Patrimonio' },
  ubicacion: { id: 'u1', nombre: 'Samaipata' },
} as unknown as AtractivoTuristico;

const servicio = {
  id: 's1',
  nombre: 'Hostal La Vispera',
  slug: 'hostal-la-vispera',
  descripcion: 'Alojamiento ecológico.',
  imagenPrincipal: 'https://example.com/vispera.jpg',
  pilarSostenibilidad: NivelPilar.Ambiental,
  categoriaNombre: 'Hospedaje',
} as unknown as ServicioTuristico;

function renderEs(ui: React.ReactElement) {
  return render(
    <NextIntlClientProvider locale="es" messages={es}>
      {ui}
    </NextIntlClientProvider>
  );
}

describe('catalog cards are real links', () => {
  it('AtractivoCard renders a locale-aware link to the attraction', () => {
    renderEs(<AtractivoCard atractivo={atractivo} />);

    expect(screen.getByRole('link', { name: /El Fuerte/ })).toHaveAttribute('href', '/es/atractivos/el-fuerte');
  });

  it('ServicioCard renders a locale-aware link to the service', () => {
    renderEs(<ServicioCard servicio={servicio} />);

    expect(screen.getByRole('link', { name: /Hostal La Vispera/ })).toHaveAttribute('href', '/es/servicios/hostal-la-vispera');
  });

  it('AtractivosGrid cards link to the attraction without wrapping the favorite button', () => {
    renderEs(<AtractivosGrid items={[atractivo]} />);

    const link = screen.getByRole('link', { name: /El Fuerte/ });
    expect(link).toHaveAttribute('href', '/es/atractivos/el-fuerte');
    for (const button of screen.queryAllByRole('button')) {
      expect(link).not.toContainElement(button);
    }
  });
});
