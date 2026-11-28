import { render, screen } from '@testing-library/react';
import { WhatsAppButton } from '@/components/shared/WhatsAppButton';

// Mock logger
vi.mock('@/lib/logger', () => ({
  logger: { warn: vi.fn(), info: vi.fn(), error: vi.fn() },
}));

// Mock api-client
vi.mock('@/lib/api-client', () => ({
  default: {
    post: vi.fn().mockResolvedValue({ data: { url: 'https://wa.me/59177788999' } }),
  },
}));

// Mock telemetria
vi.mock('@/lib/api/telemetria', () => ({
  trackInteraccion: vi.fn(),
}));

describe('WhatsAppButton', () => {
  it('renderiza con numero', () => {
    render(
      <WhatsAppButton
        numero="59177788999"
        nombreEntidad="El Fuerte"
        tipoEntidad="atractivo"
        entidadId="1"
      />
    );
    expect(screen.getByText('WhatsApp')).toBeInTheDocument();
    expect(screen.getByRole('button')).not.toBeDisabled();
  });

  it('sin numero el boton esta deshabilitado', () => {
    render(
      <WhatsAppButton
        numero=""
        nombreEntidad="El Fuerte"
        tipoEntidad="atractivo"
        entidadId="1"
      />
    );
    expect(screen.getByRole('button')).toBeDisabled();
  });
});
