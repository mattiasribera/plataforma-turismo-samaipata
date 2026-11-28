describe('logBusqueda', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.resetModules();
    fetchMock.mockReset().mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    vi.stubEnv('NEXT_PUBLIC_API_URL', 'http://api.test');
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
  });

  it('posts the term and result count as JSON to the API search log', async () => {
    const { logBusqueda } = await import('@/lib/api/busquedas');

    logBusqueda('cascada', 3);

    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe('http://api.test/api/buscar/log');
    expect(init).toMatchObject({ method: 'POST', headers: { 'Content-Type': 'application/json' } });
    expect(JSON.parse(init.body)).toEqual({ termino: 'cascada', resultadosCount: 3 });
  });

  it('swallows network failures', async () => {
    fetchMock.mockRejectedValue(new TypeError('offline'));
    const { logBusqueda } = await import('@/lib/api/busquedas');

    expect(() => logBusqueda('cascada', 0)).not.toThrow();
    await Promise.resolve();
  });
});
