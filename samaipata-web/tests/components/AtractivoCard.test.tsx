import { render as rtlRender, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { AtractivoCard } from '@/components/shared/AtractivoCard';
import { NivelPilar } from '@/types';
import es from '@/messages/es.json';

// The card renders next-intl's locale-aware Link, which needs a locale provider
// and binds next/navigation's redirect helpers at import time.
vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn(), prefetch: vi.fn() }),
  usePathname: () => '/',
  useSearchParams: () => new URLSearchParams(),
  useParams: () => ({}),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
}));

const render = (ui: React.ReactElement) =>
  rtlRender(
    <NextIntlClientProvider locale="es" messages={es}>
      {ui}
    </NextIntlClientProvider>
  );

const mockAtractivo = {
  id: '1',
  ubicacionId: 'u1',
  categoriaId: 'c1',
  nombre: 'El Fuerte',
  slug: 'el-fuerte',
  descripcion: 'El petroglifo más grande del mundo, declarado Patrimonio de la Humanidad por la UNESCO.',
  descripcionLarga: null,
  imagenUrl: 'https://example.com/fuerte.jpg',
  galeria: [],
  galeriaImagenesJson: null,
  altitudMetros: null,
  tiempoVisitaMinutos: 120,
  dificultad: null,
  mejorEpoca: null,
  precioAproximado: null,
  rangoPrecio: null,
  moneda: 'BOB',
  horarioApertura: null,
  horarioCierre: null,
  diasAbiertoJson: null,
  requiereGuia: false,
  esPatrimonio: true,
  visitasCount: 1000,
  likesCount: 250,
  esDestacado: true,
  esActivo: true,
  ubicacionUrl: null,
  whatsApp: null,
  puntuacion: 4.8,
  latitud: -18.179,
  longitud: -63.674,
  createdAt: '2024-01-01',
  updatedAt: '2024-06-01',
  deletedAt: null,
  atractivoEtiquetas: [],
  ordenDisplay: null,
  pilarSostenibilidad: NivelPilar.Cultural,
  categoria: {
    id: 'c1',
    nombre: 'Patrimonio',
    slug: 'patrimonio-historia',
    icono: null,
    color: null,
    ordenDisplay: 1,
    esActiva: true,
    atractivos: null,
    servicios: null,
  },
  ubicacion: {
    id: 'u1',
    nombre: 'Samaipata',
    latitud: -18.179,
    longitud: -63.674,
    direccion: 'Samaipata, Santa Cruz',
    telefono: null,
    email: null,
    sitioWeb: null,
    createdAt: '2024-01-01',
    updatedAt: '2024-06-01',
  },
};

describe('AtractivoCard', () => {
  it('renderiza nombre y descripcion del atractivo', () => {
    render(<AtractivoCard atractivo={mockAtractivo} />);
    expect(screen.getByText('El Fuerte')).toBeInTheDocument();
    expect(screen.getByText(/petroglifo más grande del mundo/)).toBeInTheDocument();
  });

  it('renderiza badge "Imperdible" cuando esDestacado es true', () => {
    render(<AtractivoCard atractivo={mockAtractivo} />);
    expect(screen.getByText('Imperdible')).toBeInTheDocument();
  });

  it('renderiza badge de categoria', () => {
    render(<AtractivoCard atractivo={mockAtractivo} />);
    expect(screen.getByText('Historia')).toBeInTheDocument();
  });

  it('no renderiza badge "Imperdible" cuando esDestacado es false', () => {
    const noDestacado = { ...mockAtractivo, esDestacado: false };
    render(<AtractivoCard atractivo={noDestacado} />);
    expect(screen.queryByText('Imperdible')).not.toBeInTheDocument();
  });
});
