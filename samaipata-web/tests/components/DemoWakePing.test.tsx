import { render } from '@testing-library/react';

async function loadComponent() {
  // Fresh module per test: the "already pinged" guard lives at module scope.
  vi.resetModules();
  return (await import('@/components/shared/DemoWakePing')).DemoWakePing;
}

describe('DemoWakePing', () => {
  let fetchMock: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    fetchMock = vi.fn().mockResolvedValue(new Response('{}', { status: 200 }));
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
  });

  it('pings the API health endpoint once in a demo build', async () => {
    vi.stubEnv('NEXT_PUBLIC_DEMO_MODE', 'true');
    const DemoWakePing = await loadComponent();

    const { container, rerender } = render(<DemoWakePing />);
    rerender(<DemoWakePing />);
    render(<DemoWakePing />);

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(fetchMock.mock.calls[0][0]).toBe('/api/health');
    expect(container).toBeEmptyDOMElement();
  });

  it('swallows a failed ping without rendering anything', async () => {
    vi.stubEnv('NEXT_PUBLIC_DEMO_MODE', 'true');
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));
    const DemoWakePing = await loadComponent();

    const { container } = render(<DemoWakePing />);
    await Promise.resolve();

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(container).toBeEmptyDOMElement();
  });

  it('does not ping outside a demo build', async () => {
    vi.stubEnv('NEXT_PUBLIC_DEMO_MODE', '');
    const DemoWakePing = await loadComponent();

    const { container } = render(<DemoWakePing />);

    expect(fetchMock).not.toHaveBeenCalled();
    expect(container).toBeEmptyDOMElement();
  });
});
