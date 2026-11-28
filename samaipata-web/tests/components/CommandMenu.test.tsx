import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { CommandMenu } from '@/components/shared/CommandMenu';
import { buscarGlobal } from '@/lib/api-client';
import { logBusqueda } from '@/lib/api/busquedas';

vi.mock('next-intl', () => ({ useLocale: () => 'es' }));
vi.mock('@/lib/api-client', () => ({ buscarGlobal: vi.fn() }));
vi.mock('@/lib/api/busquedas', () => ({ logBusqueda: vi.fn() }));

describe('CommandMenu search logging', () => {
  beforeAll(() => {
    vi.stubGlobal('ResizeObserver', vi.fn(() => ({ observe: vi.fn(), unobserve: vi.fn(), disconnect: vi.fn() })));
    Element.prototype.scrollIntoView = vi.fn();
  });

  beforeEach(() => {
    vi.mocked(buscarGlobal).mockReset().mockResolvedValue([]);
    vi.mocked(logBusqueda).mockReset();
  });

  it('logs the finished search through the API helper when the visitor presses Enter', async () => {
    render(<CommandMenu open onOpenChange={vi.fn()} />);
    fireEvent.change(screen.getByPlaceholderText('Buscar atractivos, servicios...'), { target: { value: 'Cascada' } });
    await waitFor(() => expect(buscarGlobal).toHaveBeenCalledWith('Cascada', 8));
    // The framer-motion test mock remounts its children on every render, so query the input again.
    fireEvent.keyDown(screen.getByPlaceholderText('Buscar atractivos, servicios...'), { key: 'Enter' });

    expect(logBusqueda).toHaveBeenCalledTimes(1);
    expect(logBusqueda).toHaveBeenCalledWith('cascada', 0);
  });

  it('does not log while the visitor is only typing', async () => {
    render(<CommandMenu open onOpenChange={vi.fn()} />);

    fireEvent.change(screen.getByPlaceholderText('Buscar atractivos, servicios...'), { target: { value: 'cas' } });
    await waitFor(() => expect(buscarGlobal).toHaveBeenCalledWith('cas', 8));

    expect(logBusqueda).not.toHaveBeenCalled();
  });
});
