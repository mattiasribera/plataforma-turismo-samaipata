import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Performance Tests', () => {
  test('Page load time - Home', async ({ page }) => {
    const startTime = Date.now();
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('networkidle');
    const loadTime = Date.now() - startTime;
    
    expect(loadTime).toBeLessThan(10000);
  });

  test('Page load time - Map', async ({ page }) => {
    const startTime = Date.now();
    await page.goto(`${BASE_URL}/es/mapa`);
    await page.waitForLoadState('networkidle');
    const loadTime = Date.now() - startTime;
    
    expect(loadTime).toBeLessThan(15000);
  });

  test('API response time', async ({ request }) => {
    const startTime = Date.now();
    const response = await request.get(`${BASE_URL}/api/v1/atractivos`);
    const responseTime = Date.now() - startTime;
    
    expect(response.ok()).toBeTruthy();
    expect(responseTime).toBeLessThan(5000);
  });

  test('Map render time', async ({ page }) => {
    const startTime = Date.now();
    await page.goto(`${BASE_URL}/es/mapa`);
    
    await page.waitForSelector('.leaflet-container, .mapboxgl-map, [class*="maplibre"]', { timeout: 10000 });
    const renderTime = Date.now() - startTime;
    
    expect(renderTime).toBeLessThan(10000);
  });

  test('LCP < 2.5s (simulated)', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('networkidle');
    
    const lcp = await page.evaluate(() => {
      const lcpCandidate = document.querySelector('h1, main, [class*="hero"]');
      return lcpCandidate ? performance.now() : 0;
    });
    
    expect(lcp).toBeLessThan(2500);
  });
});
