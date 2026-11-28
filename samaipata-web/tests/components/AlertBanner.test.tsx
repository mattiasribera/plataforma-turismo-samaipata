import { render, screen } from '@testing-library/react';
import { AlertBanner } from '@/components/shared/AlertBanner';

const mockAlertas = [
  {
    id: 'a1',
    titulo: 'Cierre temporal',
    descripcion: 'Tramo cerrado por derrumbe',
    tipo: 'cierre',
    tipoValor: 0,
    severidad: 'critica',
    severidadValor: 2,
    zonaAfectada: 'RN7 km 45',
    fechaInicio: '2025-01-01',
    fechaFin: null,
    activa: true,
    creadaPor: 'admin',
    createdAt: '2025-01-01',
  },
  {
    id: 'a2',
    titulo: 'Lluvias intensas',
    descripcion: 'Precaución al conducir',
    tipo: 'clima',
    tipoValor: 1,
    severidad: 'advertencia',
    severidadValor: 1,
    zonaAfectada: null,
    fechaInicio: '2025-01-02',
    fechaFin: null,
    activa: true,
    creadaPor: 'admin',
    createdAt: '2025-01-02',
  },
];

const mockUseAlertasPolling = vi.hoisted(() => vi.fn());

vi.mock('@/hooks/useAlertasPolling', () => ({
  useAlertasPolling: mockUseAlertasPolling,
}));

describe('AlertBanner', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('sin alertas no renderiza nada', () => {
    mockUseAlertasPolling.mockReturnValue({
      alertas: [],
      isLoading: false,
      error: null,
    });
    const { container } = render(<AlertBanner />);
    expect(container.innerHTML).toBe('');
  });

  it('con alertas muestra contenido', () => {
    mockUseAlertasPolling.mockReturnValue({
      alertas: mockAlertas,
      isLoading: false,
      error: null,
    });
    render(<AlertBanner />);
    expect(screen.getByText('Cierre temporal')).toBeInTheDocument();
    expect(screen.getByText('Lluvias intensas')).toBeInTheDocument();
  });

  it('alerta critica no tiene boton cerrar (solo advertencia lo tiene)', () => {
    mockUseAlertasPolling.mockReturnValue({
      alertas: mockAlertas,
      isLoading: false,
      error: null,
    });
    render(<AlertBanner />);
    const closeButtons = screen.getAllByRole('button', { name: /cerrar/i });
    expect(closeButtons).toHaveLength(1);
  });
});
