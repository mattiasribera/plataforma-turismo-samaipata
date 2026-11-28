import { render, screen } from '@testing-library/react';
import SafeImage from '@/components/ui/SafeImage';

// Mock media helpers
vi.mock('@/lib/media', () => ({
  getMediaUrl: (url: string | null | undefined) => url || null,
  getCloudinaryOptimizedUrl: (url: string) => url,
}));

describe('SafeImage', () => {
  it('renderiza con src valido', () => {
    render(<SafeImage src="https://example.com/img.jpg" alt="Test image" />);
    const img = screen.getByAltText('Test image');
    expect(img).toBeInTheDocument();
  });

  it('renderiza fallback cuando src es null', () => {
    render(<SafeImage src={null} alt="Null image" />);
    expect(screen.getByText('Null image')).toBeInTheDocument();
  });

  it('no explota sin props opcionales (fallback renderiza texto)', () => {
    const { container } = render(<SafeImage alt="Minimal" />);
    expect(container.textContent).toContain('Minimal');
  });
});
