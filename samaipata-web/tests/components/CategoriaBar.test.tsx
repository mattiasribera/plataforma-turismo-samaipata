import { render, screen, fireEvent } from '@testing-library/react';
import { CategoriaBar } from '@/components/shared/CategoriaBar';

const mockCategorias = [
  {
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
  {
    id: 'c2',
    nombre: 'Naturaleza',
    slug: 'naturaleza-senderismo',
    icono: null,
    color: null,
    ordenDisplay: 2,
    esActiva: true,
    atractivos: null,
    servicios: null,
  },
];

vi.mock('@/hooks/useCategorias', () => ({
  useCategorias: () => ({
    data: mockCategorias,
    isLoading: false,
  }),
}));

describe('CategoriaBar', () => {
  it('renderiza categorias', () => {
    render(<CategoriaBar categoriaSeleccionada={null} onSelect={vi.fn()} />);
    expect(screen.getByText('Todos')).toBeInTheDocument();
    expect(screen.getByText('Patrimonio')).toBeInTheDocument();
    expect(screen.getByText('Naturaleza')).toBeInTheDocument();
  });

  it('click en categoria llama onSelect con slug', () => {
    const onSelect = vi.fn();
    render(<CategoriaBar categoriaSeleccionada={null} onSelect={onSelect} />);
    fireEvent.click(screen.getByText('Patrimonio'));
    expect(onSelect).toHaveBeenCalledWith('patrimonio-historia');
  });

  it('click en "Todos" llama onSelect con null', () => {
    const onSelect = vi.fn();
    render(<CategoriaBar categoriaSeleccionada="patrimonio-historia" onSelect={onSelect} />);
    fireEvent.click(screen.getByText('Todos'));
    expect(onSelect).toHaveBeenCalledWith(null);
  });
});
